#!/usr/bin/env bash
# ============================================================
# Hook: PostToolUse → matcher: Edit|Write|MultiEdit
# Evento: Disparado APÓS editar ou criar um arquivo com sucesso.
# Propósito:
#   1. Rodar `dotnet format` no arquivo modificado.
#   2. Se for arquivo de teste (*Tests.cs), rodar `dotnet test`
#      apenas no projeto de testes correspondente.
#   3. Se for arquivo de domínio/aplicação, fazer build rápido
#      para detectar erros de compilação imediatamente.
#   4. Verificar se há setters públicos em entidades de domínio.
#
# PostToolUse NÃO pode desfazer a ação — a edição já ocorreu.
# Use stderr para passar feedback ao Claude sobre o que corrigir.
# ============================================================

set -uo pipefail   # sem -e para não abortar no primeiro erro de build

INPUT=$(cat)
TOOL_NAME=$(echo "$INPUT"  | jq -r '.tool_name // ""')
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/post-edit.log"
BUILD_CACHE="$LOG_DIR/.last-build-status"

# ── Coletar arquivo(s) editado(s) ──────────────────────────
if [ "$TOOL_NAME" = "MultiEdit" ]; then
  FILE_PATHS=$(echo "$INPUT" | jq -r '.tool_input.file_paths[]? // empty' 2>/dev/null)
else
  FILE_PATHS=$(echo "$INPUT" | jq -r '.tool_input.file_path // ""')
fi

[ -z "$FILE_PATHS" ] && exit 0

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] POST-EDIT | session=$SESSION_ID | tool=$TOOL_NAME" >> "$LOGFILE"

# ── Funções auxiliares ──────────────────────────────────────
find_project_for_file() {
  local file="$1"
  local dir
  dir=$(dirname "$file")
  while [ "$dir" != "/" ] && [ "$dir" != "." ]; do
    if ls "$dir"/*.csproj &>/dev/null 2>&1; then
      ls "$dir"/*.csproj | head -1
      return 0
    fi
    dir=$(dirname "$dir")
  done
  echo ""
}

find_test_project_for_source() {
  local source_project="$1"
  local project_name
  project_name=$(basename "$source_project" .csproj)
  local test_project="$CLAUDE_PROJECT_DIR/tests/${project_name}.Tests/${project_name}.Tests.csproj"
  if [ -f "$test_project" ]; then
    echo "$test_project"
  else
    echo ""
  fi
}

FEEDBACK=""
HAS_ERROR=0

while IFS= read -r FILE_PATH; do
  [ -z "$FILE_PATH" ] && continue
  [ ! -f "$FILE_PATH" ] && continue

  BASENAME=$(basename "$FILE_PATH")
  EXT="${BASENAME##*.}"

  echo "  Processando: $FILE_PATH" >> "$LOGFILE"

  # ── Passo 1: dotnet format (apenas para .cs) ─────────────
  if [ "$EXT" = "cs" ]; then
    PROJECT_FILE=$(find_project_for_file "$FILE_PATH")
    if [ -n "$PROJECT_FILE" ]; then
      FORMAT_OUT=$(dotnet format "$PROJECT_FILE" \
        --include "$FILE_PATH" \
        --severity warn \
        --no-restore 2>&1)
      FORMAT_EXIT=$?
      echo "  dotnet format exit=$FORMAT_EXIT" >> "$LOGFILE"
      if [ $FORMAT_EXIT -ne 0 ]; then
        FEEDBACK="${FEEDBACK}\n⚠️  dotnet format falhou em $BASENAME:\n$FORMAT_OUT"
        HAS_ERROR=1
      fi
    fi
  fi

  # ── Passo 2: Verificar setter público em entidade de domínio ──
  if echo "$FILE_PATH" | grep -q "Mytril.Identity.Domain/Entities" && [ "$EXT" = "cs" ]; then
    # Padrão: "public ... SomeProperty { get; set; }" em classe não-DTO
    PUBLIC_SETTERS=$(grep -nE "public\s+\S+\s+\w+\s*\{\s*get;\s*set;\s*\}" "$FILE_PATH" 2>/dev/null || true)
    if [ -n "$PUBLIC_SETTERS" ]; then
      FEEDBACK="${FEEDBACK}\n🚨 SETTER PÚBLICO em entidade de domínio '$BASENAME':\n$PUBLIC_SETTERS\nEntidades de domínio devem usar 'private set;' ou somente 'get;'. Mutations via métodos de domínio."
      HAS_ERROR=1
    fi
  fi

  # ── Passo 3: Verificar logs de segredos em arquivos .cs ────
  if [ "$EXT" = "cs" ]; then
    SECRET_LOGS=$(grep -nE "Log\w*\(.*[Pp]assword|Log\w*\(.*[Tt]oken|Log\w*\(.*[Hh]ash" "$FILE_PATH" 2>/dev/null || true)
    if [ -n "$SECRET_LOGS" ]; then
      FEEDBACK="${FEEDBACK}\n🔐 RISCO DE SEGURANÇA em '$BASENAME' — possível log de segredo:\n$SECRET_LOGS\nNunca logar passwords, tokens ou hashes."
      HAS_ERROR=1
    fi
  fi

  # ── Passo 4: Build do projeto correspondente ───────────────
  if [ "$EXT" = "cs" ]; then
    PROJECT_FILE=$(find_project_for_file "$FILE_PATH")
    if [ -n "$PROJECT_FILE" ]; then
      BUILD_OUT=$(dotnet build "$PROJECT_FILE" \
        --no-restore \
        --verbosity quiet 2>&1)
      BUILD_EXIT=$?
      echo "  dotnet build exit=$BUILD_EXIT" >> "$LOGFILE"

      if [ $BUILD_EXIT -ne 0 ]; then
        echo "FAIL" > "$BUILD_CACHE"
        ERRORS=$(echo "$BUILD_OUT" | grep -E "error CS|Error" | head -10)
        FEEDBACK="${FEEDBACK}\n❌ BUILD FALHOU em $(basename "$PROJECT_FILE"):\n$ERRORS"
        HAS_ERROR=1
      else
        echo "OK" > "$BUILD_CACHE"
      fi
    fi
  fi

  # ── Passo 5: Rodar testes se for arquivo de teste ──────────
  if echo "$BASENAME" | grep -qE "Tests\.cs$|Test\.cs$"; then
    PROJECT_FILE=$(find_project_for_file "$FILE_PATH")
    if [ -n "$PROJECT_FILE" ]; then
      TEST_OUT=$(dotnet test "$PROJECT_FILE" \
        --no-restore \
        --no-build \
        --verbosity normal \
        --filter "FullyQualifiedName~$(basename "$BASENAME" .cs)" 2>&1)
      TEST_EXIT=$?
      echo "  dotnet test exit=$TEST_EXIT" >> "$LOGFILE"

      if [ $TEST_EXIT -ne 0 ]; then
        FAILED=$(echo "$TEST_OUT" | grep -E "Failed|Error" | head -5)
        FEEDBACK="${FEEDBACK}\n🔴 TESTES FALHARAM em $(basename "$PROJECT_FILE"):\n$FAILED"
        HAS_ERROR=1
      else
        PASSED=$(echo "$TEST_OUT" | grep -E "passed" | tail -1)
        echo "  ✅ $PASSED" >> "$LOGFILE"
      fi
    fi
  fi

  # ── Passo 6: Verificar migration pendente após mudança em entidade ──
  if echo "$FILE_PATH" | grep -q "Domain/Entities" && [ "$EXT" = "cs" ]; then
    FEEDBACK="${FEEDBACK}\n💡 Entidade de domínio modificada. Verifique se uma nova migration EF Core é necessária:\n   dotnet ef migrations add <NomeDaMigration> --project src/Mytril.Identity.Infrastructure --startup-project src/Mytril.Identity.Api"
  fi

done <<< "$FILE_PATHS"

# ── Enviar feedback ao Claude se houver problemas ──────────
if [ $HAS_ERROR -ne 0 ] && [ -n "$FEEDBACK" ]; then
  echo -e "$FEEDBACK" >&2
fi

exit 0
