#!/usr/bin/env bash
# ============================================================
# Hook: Stop
# Evento: Disparado toda vez que o Claude termina de responder.
# Propósito:
#   1. Executar suite completa de testes se houver mudanças.
#   2. Verificar regras de arquitetura (dependências entre projetos).
#   3. Resumir o estado do projeto no log.
#
# NOTA: Stop não suporta matcher. Sempre dispara ao final.
# NOTA: Stop hooks não disparam em interrupções do usuário.
# ============================================================

set -uo pipefail

INPUT=$(cat)
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/stop.log"
BUILD_CACHE="$LOG_DIR/.last-build-status"

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] STOP | session=$SESSION_ID" >> "$LOGFILE"

# ── Verificar se há arquivos .cs modificados no git ────────
CHANGED_CS=$(git -C "$CLAUDE_PROJECT_DIR" diff --name-only HEAD 2>/dev/null | grep "\.cs$" | wc -l | tr -d ' ')

if [ "$CHANGED_CS" -eq "0" ]; then
  echo "  Nenhum arquivo .cs modificado. Pulando verificações." >> "$LOGFILE"
  exit 0
fi

echo "  Arquivos .cs modificados: $CHANGED_CS" >> "$LOGFILE"
FEEDBACK=""
HAS_ISSUE=0

# ── Verificação 1: Build da solução completa ───────────────
if [ -f "$CLAUDE_PROJECT_DIR"/*.sln ] || ls "$CLAUDE_PROJECT_DIR"/*.sln &>/dev/null 2>&1; then
  BUILD_OUT=$(dotnet build "$CLAUDE_PROJECT_DIR" \
    --no-restore \
    --verbosity quiet 2>&1)
  BUILD_EXIT=$?

  if [ $BUILD_EXIT -ne 0 ]; then
    echo "FAIL" > "$BUILD_CACHE"
    ERRORS=$(echo "$BUILD_OUT" | grep -E "error CS" | head -5)
    FEEDBACK="${FEEDBACK}\n❌ Build da solução com erros:\n$ERRORS"
    HAS_ISSUE=1
  else
    echo "OK" > "$BUILD_CACHE"
    echo "  Build: OK" >> "$LOGFILE"
  fi
fi

# ── Verificação 2: Suite de testes (se build OK) ───────────
LAST_BUILD=$(cat "$BUILD_CACHE" 2>/dev/null || echo "unknown")

if [ "$LAST_BUILD" = "OK" ]; then
  TEST_OUT=$(dotnet test "$CLAUDE_PROJECT_DIR" \
    --no-restore \
    --no-build \
    --verbosity normal 2>&1)
  TEST_EXIT=$?

  PASSED=$(echo "$TEST_OUT"  | grep -oE "[0-9]+ passed"  | tail -1 || echo "0 passed")
  FAILED=$(echo "$TEST_OUT"  | grep -oE "[0-9]+ failed"  | tail -1 || echo "0 failed")
  SKIPPED=$(echo "$TEST_OUT" | grep -oE "[0-9]+ skipped" | tail -1 || echo "0 skipped")

  echo "  Tests: $PASSED | $FAILED | $SKIPPED" >> "$LOGFILE"

  if [ $TEST_EXIT -ne 0 ]; then
    FAILED_LIST=$(echo "$TEST_OUT" | grep -E "Failed " | head -5)
    FEEDBACK="${FEEDBACK}\n🔴 Testes falhando ($FAILED):\n$FAILED_LIST\nPor favor, corrija os testes antes de continuar."
    HAS_ISSUE=1
  else
    echo "  ✅ Todos os testes passaram: $PASSED" >> "$LOGFILE"
  fi
fi

# ── Verificação 3: Regras de arquitetura (dependências) ────
# Verifica se Domain referencia projetos proibidos
DOMAIN_PROJ="$CLAUDE_PROJECT_DIR/src/Mytril.Identity.Domain/Mytril.Identity.Domain.csproj"
if [ -f "$DOMAIN_PROJ" ]; then
  BAD_REFS=$(grep -E "ProjectReference.*Mytril\.Identity\.(Infrastructure|Application|Api)" "$DOMAIN_PROJ" 2>/dev/null || true)
  if [ -n "$BAD_REFS" ]; then
    FEEDBACK="${FEEDBACK}\n🚨 VIOLAÇÃO DE ARQUITETURA: Domain.csproj referencia camada proibida:\n$BAD_REFS"
    HAS_ISSUE=1
  fi
fi

APP_PROJ="$CLAUDE_PROJECT_DIR/src/Mytril.Identity.Application/Mytril.Identity.Application.csproj"
if [ -f "$APP_PROJ" ]; then
  BAD_REFS=$(grep -E "ProjectReference.*Mytril\.Identity\.(Infrastructure|Api)" "$APP_PROJ" 2>/dev/null || true)
  if [ -n "$BAD_REFS" ]; then
    FEEDBACK="${FEEDBACK}\n🚨 VIOLAÇÃO DE ARQUITETURA: Application.csproj referencia Infrastructure ou Api:\n$BAD_REFS"
    HAS_ISSUE=1
  fi
fi

# ── Verificação 4: Setters públicos em entidades de domínio ─
ENTITY_FILES=$(find "$CLAUDE_PROJECT_DIR/src/Mytril.Identity.Domain/Entities" -name "*.cs" 2>/dev/null)
for ef in $ENTITY_FILES; do
  SETTERS=$(grep -nE "public\s+\S+\s+\w+\s*\{\s*get;\s*set;\s*\}" "$ef" 2>/dev/null || true)
  if [ -n "$SETTERS" ]; then
    FEEDBACK="${FEEDBACK}\n⚠️ Setter público em $(basename "$ef"):\n$SETTERS"
    HAS_ISSUE=1
  fi
done

# ── Enviar feedback ao Claude via stderr ───────────────────
if [ $HAS_ISSUE -ne 0 ] && [ -n "$FEEDBACK" ]; then
  echo -e "=== Verificações pós-resposta ===$FEEDBACK" >&2
fi

exit 0
