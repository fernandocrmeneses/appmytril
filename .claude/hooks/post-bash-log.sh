#!/usr/bin/env bash
# ============================================================
# Hook: PostToolUse → matcher: Bash
# Evento: Disparado APÓS execução bem-sucedida de um Bash.
# Propósito:
#   1. Registrar todos os comandos executados com resultado.
#   2. Detectar comandos dotnet test e reportar cobertura.
#   3. Detectar dotnet ef migrations e validar sucesso.
# ============================================================

set -uo pipefail

INPUT=$(cat)
COMMAND=$(echo "$INPUT"    | jq -r '.tool_input.command // ""')
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')
RESPONSE=$(echo "$INPUT"   | jq -r '.tool_response // ""' 2>/dev/null | head -c 500)

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/bash-commands.log"
BUILD_CACHE="$LOG_DIR/.last-build-status"

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] POST-BASH | session=$SESSION_ID" >> "$LOGFILE"
echo "  cmd: $COMMAND" >> "$LOGFILE"

# ── Detectar resultado de dotnet build ─────────────────────
if echo "$COMMAND" | grep -qE "dotnet build"; then
  if echo "$RESPONSE" | grep -qE "Build succeeded"; then
    echo "OK" > "$BUILD_CACHE"
    echo "  build: SUCCESS" >> "$LOGFILE"
  elif echo "$RESPONSE" | grep -qE "Error\(s\)|Build FAILED"; then
    echo "FAIL" > "$BUILD_CACHE"
    echo "  build: FAILED" >> "$LOGFILE"
  fi
fi

# ── Detectar resultado de dotnet test ──────────────────────
if echo "$COMMAND" | grep -qE "dotnet test"; then
  PASSED=$(echo "$RESPONSE" | grep -oE "[0-9]+ passed" | head -1 || echo "?")
  FAILED=$(echo "$RESPONSE" | grep -oE "[0-9]+ failed" | head -1 || echo "0")
  SKIPPED=$(echo "$RESPONSE" | grep -oE "[0-9]+ skipped" | head -1 || echo "0")

  echo "  tests: $PASSED | failed: $FAILED | skipped: $SKIPPED" >> "$LOGFILE"

  # Reportar para stderr (visível ao Claude em verbose mode Ctrl+O)
  if echo "$FAILED" | grep -qE "^[1-9]"; then
    echo "⚠️  Testes falharam: $FAILED. Corrija antes de continuar." >&2
  fi
fi

# ── Detectar dotnet ef migrations add ──────────────────────
if echo "$COMMAND" | grep -qE "dotnet ef migrations add"; then
  MIGRATION_NAME=$(echo "$COMMAND" | grep -oE "add \S+" | awk '{print $2}')
  echo "  migration added: $MIGRATION_NAME" >> "$LOGFILE"
fi

# ── Detectar dotnet ef database update ─────────────────────
if echo "$COMMAND" | grep -qE "dotnet ef database update"; then
  echo "  database updated" >> "$LOGFILE"
fi

exit 0
