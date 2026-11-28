# Skills e agentes de IA para o projeto

Seleção feita a partir do [radar-github-50k](https://github.com/marcelojacint/radar-github-50k) (catálogo de 27/11/2026, repositórios com 20 mil estrelas ou mais). O critério foi o que mais ajuda **neste** projeto: .NET MVC, multitenant, dados sensíveis, time pequeno e QA forte.

Já instalados no seu ambiente: **skill de design** (telas) e **skill de humanização de texto** (textos de interface, e-mails e documentação). Os itens abaixo complementam essas duas.

## Kit essencial (instalar agora)

O spec-kit já vem com o repositório: quem usa o Claude Code aqui recebe as skills `/speckit-*` sem instalar nada. O CLI `specify` só é preciso para atualizar a versão:

```bash
python3 -m venv ~/.local/share/spec-kit/venv
~/.local/share/spec-kit/venv/bin/pip install "git+https://github.com/github/spec-kit.git@v1.4.0"
~/.local/share/spec-kit/venv/bin/specify init --here --force --non-interactive --integration claude --script sh
```

| # | Repositório | ⭐ | Para que serve aqui | Em que coluna do quadro |
|---|---|---|---|---|
| 1 | [github/spec-kit](https://github.com/github/spec-kit) | 151,9 mil | Transforma cada card em especificação, plano técnico e lista de tarefas antes de codar. O PRD já existe, então o spec-kit trabalha card a card. **Instalado (v1.4.0)**: as skills `/speckit-*` estão em `.claude/skills/` e a constituição em `.specify/memory/constitution.md` | Refinamento → Pronto |
| 2 | [obra/superpowers](https://github.com/obra/superpowers) | 327,8 mil | Dá ao agente um processo disciplinado: planejar, escrever o teste primeiro e revisar. Casa com a regra de cobertura do PRD | Em desenvolvimento |
| 3 | [upstash/context7](https://github.com/upstash/context7) (MCP) | 65,5 mil | Documentação atualizada de .NET 10, EF Core 10 e ASP.NET Core. Evita o agente usar API antiga | Em desenvolvimento |
| 4 | [DietrichGebert/ponytail](https://github.com/DietrichGebert/ponytail) | 199,6 mil | Segura o agente para não criar abstrações à toa. Clean Architecture costuma inchar com IA | Em desenvolvimento / revisão |
| 5 | [anthropics/skills](https://github.com/anthropics/skills) | 201,2 mil | Modelo para criar as **skills próprias do projeto** (ver abaixo) | Sempre |
| 6 | [ChromeDevTools/chrome-devtools-mcp](https://github.com/ChromeDevTools/chrome-devtools-mcp) (MCP) | 59,6 mil | O agente abre a tela, lê erros de console e rede e confere se a mudança funcionou antes de pedir revisão | Em desenvolvimento / Em teste |
| 7 | [cloudflare/security-audit-skill](https://github.com/cloudflare/security-audit-skill) | 79 mil | Auditoria de segurança do código pelo próprio agente, com relatório de achados. Obrigatória nos cards de multitenancy, autenticação e LGPD | Em revisão |

## Design e interface

| Repositório | ⭐ | Uso |
|---|---|---|
| [VoltAgent/awesome-design-md](https://github.com/VoltAgent/awesome-design-md) | 129,3 mil | Base para escrever o `DESIGN.md` do produto (card E01-05), que todas as telas geradas vão seguir |
| [pbakaus/impeccable](https://github.com/pbakaus/impeccable) | 117,8 mil | Crítica e polimento de telas prontas: hierarquia, espaçamento, consistência. Complementa a skill de design que você já tem |
| [nextlevelbuilder/ui-ux-pro-max-skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) | 154,8 mil | Referências de estilo e UX na hora de criar telas novas (agenda, fluxo de agendamento) |

## Revisão, QA e segurança

| Repositório | ⭐ | Uso |
|---|---|---|
| [msitarzewski/agency-agents](https://github.com/msitarzewski/agency-agents) | 170,5 mil | Papéis prontos como subagentes: **revisor**, **QA** e **arquiteto**. Útil enquanto o time é pequeno e falta segunda pessoa para revisar |
| [alibaba/open-code-review](https://github.com/alibaba/open-code-review) | 56,8 mil | Revisão automática de PR com comentários por linha (XSS, SQL injection e falhas comuns) |
| [usestrix/strix](https://github.com/usestrix/strix) | 77,9 mil | Teste de invasão automatizado **somente contra homologação**, antes do piloto pago (card E12-06) |
| [vercel-labs/agent-browser](https://github.com/vercel-labs/agent-browser) | 54,2 mil | Alternativa ao chrome-devtools-mcp para o agente navegar e validar fluxos |

Os testes E2E oficiais continuam em **Playwright .NET + NUnit** (card E01-08). Os agentes de navegador ajudam no exploratório, não substituem a suíte.

## Documentação e arquitetura

| Repositório | ⭐ | Uso |
|---|---|---|
| [cathrynlavery/diagram-design](https://github.com/cathrynlavery/diagram-design) | 74,2 mil | Diagramas de arquitetura e fluxos com visual profissional para a documentação e para o pitch |
| [tt-a1i/archify](https://github.com/tt-a1i/archify) | 100,8 mil | Mais adiante, diagnóstico da arquitetura real do código contra a planejada |
| [multica-ai/andrej-karpathy-skills](https://github.com/multica-ai/andrej-karpathy-skills) | 236 mil | Referência de boas regras para `CLAUDE.md`/`AGENTS.md` (o deste repositório já segue a ideia) |

## Fase 2 (quando chegar lá)

| Repositório | ⭐ | Uso |
|---|---|---|
| [n8n-io/n8n](https://github.com/n8n-io/n8n) | 212,4 mil | Automações internas da operação (onboarding de clientes, alertas, relatórios para os sócios), sem misturar com o núcleo do produto |
| [modelcontextprotocol/servers](https://github.com/modelcontextprotocol/servers) | 92,3 mil | Modelo para um MCP do próprio SaaS no futuro (ex.: a dona pergunta "quantas faltas tive em outubro?" a um assistente) |

**Deixados de fora de propósito**: BMAD-METHOD e MetaGPT (geram PRD e arquitetura, que já existem aqui, e se sobrepõem ao spec-kit); frameworks de agentes como LangChain e CrewAI (o produto não tem funcionalidade de IA no MVP).

## Skills próprias do projeto (criar com anthropics/skills)

Skills curtas que codificam as regras deste repositório. Ficam em `.claude/skills/`:

1. **`nova-entidade-multitenant`**: cria entidade `ITenantOwned`, configuração EF com índice começando por `TenantId`, migration, inclusão na política de RLS e teste de isolamento.
2. **`novo-caso-de-uso`**: cria caso de uso na Application com `Resultado`/Notification, validações, testes unitários e controller fino na Web.
3. **`nova-procedure`**: cria procedure em `database/procedures/`, a migration que aplica, o wrapper Dapper e o teste de integração.
4. **`revisao-isolamento`**: checklist de revisão para PRs que mexem em consulta ou tabela: filtro, índice, RLS, teste.

## Como o fluxo fica com os agentes

```
Refinamento ─ spec-kit /specify  →  Pronto ─ spec-kit /plan + /tasks
   → Em desenvolvimento ─ superpowers (TDD) + context7 + ponytail + skills do projeto
   → Em revisão ─ agency-agents (revisor) + open-code-review + security-audit-skill (cards sensíveis)
   → Em teste ─ Playwright E2E + chrome-devtools-mcp (exploratório) + você no QA
   → Antes do piloto ─ Strix em homologação
```
