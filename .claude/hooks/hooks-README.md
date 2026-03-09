# .claude/ — Configuração do Claude Code
## Mytril Identity Service · API de Login V1.1

Este diretório contém a configuração completa do **Claude Code** para o projeto,
incluindo o `settings.json` com hooks automatizados para o ciclo de desenvolvimento .NET 10.

---

## Estrutura

```
.claude/
├── settings.json          ← Configuração central: hooks + permissões
├── CLAUDE.md              ← Guia de arquitetura para o Claude Code
├── hooks/
│   ├── session-start.sh   ← Injeta contexto do projeto na sessão
│   ├── pre-bash-guard.sh  ← Bloqueia comandos Bash perigosos (PreToolUse)
│   ├── pre-edit-guard.sh  ← Bloqueia edição de arquivos protegidos (PreToolUse)
│   ├── post-edit-dotnet.sh← Format + Build + Testes após edição (PostToolUse)
│   ├── post-bash-log.sh   ← Loga todos os comandos Bash executados (PostToolUse)
│   ├── post-bash-failure.sh← Loga falhas de comandos Bash
│   └── stop.sh            ← Suite de testes + checagem de arquitetura (Stop)
└── logs/                  ← Gerado automaticamente (git-ignored)
    ├── session.log
    ├── bash-commands.log
    ├── bash-failures.log
    ├── file-edits.log
    ├── post-edit.log
    └── stop.log
```

---

## Mapa de Hooks

| Evento | Hook | Momento | O que faz |
|--------|------|---------|-----------|
| `SessionStart` | `session-start.sh` | Início de cada sessão | Injeta contexto (.NET version, build status, migrations pendentes, regras da sessão) |
| `PreToolUse` (Bash) | `pre-bash-guard.sh` | Antes de qualquer `Bash` | Bloqueia `rm -rf`, drops de banco, acesso a `.env`, execução remota, `sudo` |
| `PreToolUse` (Edit/Write) | `pre-edit-guard.sh` | Antes de editar qualquer arquivo | Bloqueia arquivos sensíveis, violations de Clean Architecture, namespace errado |
| `PostToolUse` (Edit/Write) | `post-edit-dotnet.sh` | Após editar um arquivo .cs | `dotnet format`, build do projeto, testes do arquivo, alerta de migration |
| `PostToolUse` (Bash) | `post-bash-log.sh` | Após executar Bash com sucesso | Loga comando + resultado de build/test |
| `PostToolUseFailure` (Bash) | `post-bash-failure.sh` | Após Bash com falha | Loga erro + marca build como falho |
| `Stop` | `stop.sh` | Ao Claude terminar de responder | Build completo + suite de testes + checagem de arquitetura |

---

## Comportamento por Exit Code

Conforme a documentação oficial do Claude Code:

| Exit Code | Significado |
|-----------|-------------|
| `0` | Sucesso — ação prossegue normalmente |
| `2` | **Bloqueia** — stderr é enviado ao Claude como feedback |
| `1` (ou outro) | Erro não-bloqueador — stderr logado em verbose mode (`Ctrl+O`) |

---

## O que é verificado automaticamente

### Ao editar arquivos .cs
- `dotnet format` aplicado automaticamente no arquivo
- Build do projeto correspondente para detectar erros de compilação
- Testes do arquivo se for `*Tests.cs`
- Setters públicos em entidades de domínio (viola DDD)
- Log de secrets (passwords/tokens em código)
- Sugestão de migration se entidade de domínio foi alterada

### Ao executar Bash
- Comandos destrutivos (`rm -rf /`, `dd if=`, fork bomb) → **bloqueados**
- Drop de banco de dados → **bloqueado**
- Arquivos sensíveis (`.env`, `.pfx`, `id_rsa`) → **bloqueados**
- Execução remota `curl | bash` → **bloqueada**
- `sudo` → **bloqueado**
- Push para `main`/`master` → aviso (não bloqueia)

### Ao final de cada resposta
- Build completo da solução
- Suite de testes completa
- Referências proibidas entre projetos (`Domain → Infrastructure`)
- Setters públicos em todas as entidades de domínio

---

## Permissões

```json
"allow": dotnet *, git status/diff/log/add/commit, cat, ls, find, grep, jq
"deny":  rm -rf, sudo, curl|bash, dotnet ef database drop, --force
```

---

## Setup inicial

```bash
# Tornar todos os hooks executáveis
chmod +x .claude/hooks/*.sh

# Verificar configuração no Claude Code
/hooks

# Ver logs em tempo real durante desenvolvimento
tail -f .claude/logs/post-edit.log
tail -f .claude/logs/bash-commands.log
```

---

## Adicionar ao .gitignore

```gitignore
# Claude Code — logs gerados automaticamente
.claude/logs/
.claude/logs/.last-build-status

# Manter os hooks e configuração no controle de versão
!.claude/settings.json
!.claude/CLAUDE.md
!.claude/hooks/
```

---

## Notas de segurança

> ⚠️ **Os hooks executam com as permissões do seu usuário — sem sandbox.**
> Revise cada script antes de usar. Nunca aceite hooks de repositórios externos sem leitura prévia.

- Hooks são capturados no **início da sessão** — modificações durante a sessão exigem revisão via `/hooks`.
- Para modificar hooks em produção, edite `settings.json` e reinicie a sessão do Claude Code.
- `settings.local.json` pode sobrescrever configurações localmente sem commitar ao repositório.
