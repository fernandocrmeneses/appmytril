#!/usr/bin/env bash
# ============================================================
# Hook: PostToolUseFailure → matcher: Bash
# Evento: Disparado quando um comando Bash falha (exit != 0).
# Propósito:
#   1. Registrar o erro para diagnóstico.
#   2. Para falhas de build/test, fornecer dica de diagnóstico.
# ============================================================

set -uo pipefail

INPUT=$(cat)
COMMAND=$(echo "$INPUT"    | jq -r '.tool_input.command // ""')
ERROR=$(echo "$INPUT"      | jq -r '.error // ""')
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/bash-failures.log"
BUILD_CACHE="$LOG_DIR/.last-build-status"

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] BASH-FAILURE | session=$SESSION_ID" >> "$LOGFILE"
echo "  cmd: $COMMAND" >> "$LOGFILE"
echo "  err: $(echo "$ERROR" | head -c 300)" >> "$LOGFILE"

# Marcar build como falho se for erro de build
if echo "$COMMAND" | grep -qE "dotnet build"; then
  echo "FAIL" > "$BUILD_CACHE"
fi

exit 0
