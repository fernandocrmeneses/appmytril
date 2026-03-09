#!/usr/bin/env bash
# ============================================================
# Hook: SessionStart
# Evento: Disparado uma vez ao iniciar ou retomar uma sessão.
# Propósito: Injetar contexto do projeto .NET 10 na conversa.
# stdout → adicionado ao contexto do Claude (visível para ele).
# ============================================================

set -euo pipefail

INPUT=$(cat)                             # JSON recebido via stdin
SESSION_ID=$(echo "$INPUT" | jq -r '.session_id // "unknown"')
SOURCE=$(echo "$INPUT"     | jq -r '.source // "unknown"')   # startup|resume|clear|compact
CWD=$(echo "$INPUT"        | jq -r '.cwd // "."')

LOG_DIR="$CLAUDE_PROJECT_DIR/.claude/logs"
mkdir -p "$LOG_DIR"
LOGFILE="$LOG_DIR/session.log"

echo "[$(date -u +"%Y-%m-%dT%H:%M:%SZ")] SessionStart | id=$SESSION_ID source=$SOURCE cwd=$CWD" >> "$LOGFILE"

# ── Detectar estado atual do projeto .NET ──────────────────
SOLUTION_FILE=$(find "$CWD" -maxdepth 2 -name "*.sln" 2>/dev/null | head -1)
SOLUTION_NAME=$(basename "${SOLUTION_FILE:-.}" .sln)

CS_FILES=$(find "$CWD/src" -name "*.cs" 2>/dev/null | wc -l | tr -d ' ')
TEST_FILES=$(find "$CWD/tests" -name "*Tests.cs" 2>/dev/null | wc -l | tr -d ' ')

DOTNET_VERSION=$(dotnet --version 2>/dev/null || echo "não encontrado")

PENDING_MIGRATIONS=""
if command -v dotnet &>/dev/null; then
  PENDING_MIGRATIONS=$(dotnet ef migrations list \
    --project "$CWD/src/Mytril.Identity.Infrastructure" \
    --startup-project "$CWD/src/Mytril.Identity.Api" \
    --no-build 2>/dev/null | grep -c "^\[.*\]" 2>/dev/null || echo "0")
fi

LAST_BUILD_RESULT="desconhecido"
BUILD_CACHE="$LOG_DIR/.last-build-status"
if [ -f "$BUILD_CACHE" ]; then
  LAST_BUILD_RESULT=$(cat "$BUILD_CACHE")
fi

# ── Saída de contexto para o Claude (stdout) ──────────────
# Isso é visível ao Claude como contexto adicional no início da sessão.
cat <<EOF
=== CONTEXTO DO PROJETO — Mytril Identity Service ===

Stack         : .NET $DOTNET_VERSION · ASP.NET Core 10 · EF Core 10 · PostgreSQL 16
Solução       : $SOLUTION_NAME
Arquivos .cs  : $CS_FILES (src) | $TEST_FILES (tests)
Último build  : $LAST_BUILD_RESULT
Migrations    : $PENDING_MIGRATIONS pendente(s)

Regras obrigatórias nesta sessão:
1. Arquitetura: Clean Architecture — Domain ← Application ← Infrastructure ← Api.
   Domain NUNCA depende de infra ou application.
2. DDD: Entidades com construtor privado + factory method. Sem setters públicos.
   Mutations somente via métodos de domínio. Aggregates controlam invariantes.
3. TDD: Escreva o teste ANTES da implementação (Red → Green → Refactor).
   Use xUnit + NSubstitute para unit tests. Testcontainers para integração.
4. Soft Delete: HasQueryFilter automático no EF Core. Nunca delete físico.
   Todos os repos filtram deletedAt IS NULL automaticamente.
5. Segurança: Nunca logar password, passwordHash, accessToken, refreshToken.
   Respostas de erro de credenciais sempre genéricas (anti-enumeração).
6. Outbox Pattern: OutboxEventBus NÃO chama SaveChangesAsync.
   Use case chama SaveChanges UMA vez — atomicidade garantida.
7. CancellationToken: Todo método async recebe e propaga CancellationToken.

Arquivos de referência:
- Arquitetura : docs/Arquitetura-Software-API-Login-V1.1.md
- CLAUDE.md   : .claude/CLAUDE.md (guia completo de implementação)
=== FIM DO CONTEXTO ===
EOF

exit 0
