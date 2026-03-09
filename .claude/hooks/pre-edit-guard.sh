#!/usr/bin/env bash
# ============================================================
# Hook: PreToolUse → matcher: Edit|Write|MultiEdit
# Evento: Disparado ANTES de editar ou criar qualquer arquivo.
# Propósito:
#   1. Bloquear edição de arquivos protegidos/sensíveis.
#   2. Garantir que arquivos .cs novos sigam o namespace correto.
#   3. Bloquear violações de arquitetura óbvias no caminho do arquivo.
#
# JSON via stdin (campos relevantes):
#   .tool_name              → "Edit" | "Write" | "MultiEdit"
#   .tool_input.file_path   → caminho do arquivo (Edit/Write)
#   .tool_input.file_paths  → array de caminhos (MultiEdit)
# ============================================================

set -euo pipefail

INPUT=$(cat)
TOOL_NAME=$(echo "$INPUT"  | jq -r '.tool_name // ""')
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/file-edits.log"

# ── Coletar arquivos afetados ───────────────────────────────
if [ "$TOOL_NAME" = "MultiEdit" ]; then
  FILE_PATHS=$(echo "$INPUT" | jq -r '.tool_input.file_paths[]? // empty' 2>/dev/null)
else
  FILE_PATHS=$(echo "$INPUT" | jq -r '.tool_input.file_path // ""')
fi

if [ -z "$FILE_PATHS" ]; then
  exit 0
fi

# ── Verificar cada arquivo ──────────────────────────────────
while IFS= read -r FILE_PATH; do
  [ -z "$FILE_PATH" ] && continue

  echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] PRE-EDIT | session=$SESSION_ID | tool=$TOOL_NAME | file=$FILE_PATH" >> "$LOGFILE"

  # Regra 1: Arquivos sensíveis protegidos
  PROTECTED_PATTERNS=(
    "appsettings\.Production\.json"
    "appsettings\.Staging\.json"
    "\.env$"
    "\.env\."
    ".*\.pfx$"
    ".*\.p12$"
    "id_rsa$"
    ".*\.key$"
    "Migrations/.*\.cs$"    # migrations geradas pelo EF Core — editar manualmente
  )

  for pattern in "${PROTECTED_PATTERNS[@]}"; do
    if echo "$FILE_PATH" | grep -qE "$pattern"; then
      echo "BLOQUEADO: Edição de '$FILE_PATH' não é permitida. Arquivo protegido (padrão: $pattern)." >&2
      exit 2
    fi
  done

  # Regra 2: Violação de Clean Architecture — domain importando infra
  if echo "$FILE_PATH" | grep -q "Mytril.Identity.Domain"; then
    # Verificar conteúdo se já existe
    if [ -f "$FILE_PATH" ]; then
      if grep -qE "using Mytril\.Identity\.(Infrastructure|Application|Api)" "$FILE_PATH" 2>/dev/null; then
        echo "BLOQUEADO: Arquivo em Domain está importando Infrastructure, Application ou Api. Viola Clean Architecture." >&2
        exit 2
      fi
    fi
  fi

  # Regra 3: Violação de Clean Architecture — application importando infra
  if echo "$FILE_PATH" | grep -q "Mytril.Identity.Application"; then
    if [ -f "$FILE_PATH" ]; then
      if grep -qE "using Mytril\.Identity\.(Infrastructure|Api)" "$FILE_PATH" 2>/dev/null; then
        echo "BLOQUEADO: Arquivo em Application está importando Infrastructure ou Api. Viola Clean Architecture." >&2
        exit 2
      fi
    fi
  fi

  # Regra 4: Arquivo .cs em Domain com namespace errado
  if echo "$FILE_PATH" | grep -qE "src/Mytril\.Identity\.Domain/.*\.cs$"; then
    EXPECTED_NS="Mytril.Identity.Domain"
    if [ -f "$FILE_PATH" ]; then
      ACTUAL_NS=$(grep -m1 "^namespace " "$FILE_PATH" 2>/dev/null | awk '{print $2}' || true)
      if [ -n "$ACTUAL_NS" ] && ! echo "$ACTUAL_NS" | grep -q "^$EXPECTED_NS"; then
        echo "AVISO: Namespace '$ACTUAL_NS' não começa com '$EXPECTED_NS' em $FILE_PATH." >&2
        # exit 1 — não bloqueia, Claude recebe o aviso
        exit 1
      fi
    fi
  fi

done <<< "$FILE_PATHS"

exit 0
