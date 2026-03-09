#!/usr/bin/env bash
# ============================================================
# Hook: PreToolUse → matcher: Bash
# Evento: Disparado ANTES de executar qualquer comando Bash.
# Propósito: Bloquear comandos destrutivos/proibidos.
#
# Exit codes (documentação oficial):
#   exit 0  → prossegue normalmente
#   exit 2  → BLOQUEIA o comando; stderr é enviado ao Claude
#   exit 1  → erro não-bloqueador; stderr logado mas não enviado
# ============================================================

set -euo pipefail

INPUT=$(cat)
COMMAND=$(echo "$INPUT"    | jq -r '.tool_input.command // ""')
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/bash-commands.log"

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] PRE-BASH | session=$SESSION_ID | cmd=$COMMAND" >> "$LOGFILE"

# ── Regra 1: Bloqueio absoluto — comandos destrutivos ──────
BLOCKED_PATTERNS=(
  "rm -rf /"
  "rm -rf \*"
  "rm -rf \$"
  "> /dev/sda"
  "dd if="
  "mkfs\."
  ":(){ :|:& };:"        # fork bomb
  "chmod -R 777 /"
  "chown -R.*/"
)

for pattern in "${BLOCKED_PATTERNS[@]}"; do
  if echo "$COMMAND" | grep -qE "$pattern"; then
    echo "BLOQUEADO: Comando destrutivo detectado: '$COMMAND'" >&2
    exit 2
  fi
done

# ── Regra 2: Bloqueio — drop de banco em produção ──────────
if echo "$COMMAND" | grep -qiE "dotnet ef database drop|DROP DATABASE|DROP SCHEMA"; then
  echo "BLOQUEADO: Drop de banco de dados não é permitido via Claude Code. Execute manualmente se necessário." >&2
  exit 2
fi

# ── Regra 3: Bloqueio — secrets e arquivos sensíveis ───────
SENSITIVE_FILES=(".env" "appsettings.Production.json" "*.pfx" "*.p12" "id_rsa" ".aws/credentials")
for sf in "${SENSITIVE_FILES[@]}"; do
  if echo "$COMMAND" | grep -q "$sf"; then
    echo "BLOQUEADO: Acesso a arquivo sensível '$sf' não é permitido." >&2
    exit 2
  fi
done

# ── Regra 4: Bloqueio — execução remota de scripts ─────────
if echo "$COMMAND" | grep -qE "curl.*\|.*(bash|sh)|wget.*\|.*(bash|sh)"; then
  echo "BLOQUEADO: Execução remota de scripts (curl|wget piped to shell) não é permitida." >&2
  exit 2
fi

# ── Regra 5: Aviso — git push direto para desenv ──────
if echo "$COMMAND" | grep -qE "git push.*(origin)?.*(desenv)"; then
  echo "AVISO: Push direto para branch protegida detectado. Verifique se é intencional." >&2
  # exit 1 — não bloqueia, apenas loga
  exit 1
fi

# ── Regra 6: Bloqueio — sudo em produção ───────────────────
if echo "$COMMAND" | grep -qE "^sudo "; then
  echo "BLOQUEADO: Uso de sudo não é permitido no contexto do Claude Code." >&2
  exit 2
fi

exit 0
