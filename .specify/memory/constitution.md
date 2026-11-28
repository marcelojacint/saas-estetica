# Constituição do SaaS Estética

Princípios que toda spec, todo plano e todo PR precisam respeitar. Este arquivo resume as regras; o
detalhe operacional (comandos, convenções de nome, exemplos) está no [`AGENTS.md`](../../AGENTS.md),
que é a fonte quando houver dúvida. As duas coisas mudam juntas.

## Core Principles

### I. Isolamento de tenant (inegociável)

Nenhum estabelecimento vê dados de outro, nem por erro de código. Todos ficam num único banco (ADR 0005),
com a empresa (`Tenants`) como raiz: todo dado de estabelecimento implementa `ITenantOwned`, aponta para a
empresa por chave estrangeira e passa pelas três barreiras: filtro de consulta do EF, `TenantInterceptor`
na gravação e Row-Level Security no SQL Server. Índices únicos e chaves alternativas começam por
`TenantId`. Tabela nova com `TenantId` entra na política de RLS pela migration, e entidade nova ganha
exemplo em `ExemplosDeIsolamento`. Só a área Plataforma ignora o filtro de tenant, de forma explícita e
registrada no log de segurança. Qualquer feature que leia ou grave dado de estabelecimento sem tenant
conhecido precisa explicar no plano como o tenant é descoberto.

Motivo: é o risco crítico do produto (PRD, seção 12) e o que sustenta a promessa de privacidade e a LGPD.

### II. Camadas da Clean Architecture

`Domain` não referencia nada; `Application` só conhece o Domain e define interfaces; `Infrastructure`
implementa essas interfaces; a `Web` não acessa o `DbContext` direto e referencia a Infrastructure só
para registrar serviços. Um caso de uso por classe na Application, controllers finos na Web.

Motivo: manter as regras testáveis sem banco e permitir trocar infraestrutura (gateway, e-mail) sem
reescrever o domínio. O teste de arquitetura confere as referências.

### III. Testes primeiro, contra dependências reais

Toda mudança de comportamento começa por um teste que falha. Regra de domínio e caso de uso têm teste
unitário; persistência, isolamento e páginas têm teste de integração com SQL Server real
(Testcontainers) e a aplicação de verdade (`WebApplicationFactory`). Um teste só vale se já foi visto
falhando pelo motivo certo. Cobertura mínima de 70% em Domain e Application (PRD, seção 8).

Motivo: o produto depende de regras de banco (RLS, procedures, concorrência) que mocks não reproduzem.

### IV. Regra de negócio vira notificação, não exceção

Regra de negócio violada volta como `Notificacao` no `Resultado` do caso de uso, e o controller a mostra
no campo ou num aviso. Exceção fica para falha de infraestrutura e violação de segurança (isolamento,
acesso indevido).

Motivo: a interface precisa de mensagens claras para a dona e a cliente; exceção esconde a regra.

### V. Dados com cuidado

Datas em `DateTimeOffset` UTC no banco, convertidas para o fuso do estabelecimento só na tela. IDs
`Guid` versão 7 gerados na aplicação. Segredos e dados pessoais nunca no código, nos logs ou nas
mensagens de commit (a única exceção é a senha do SQL Server local de desenvolvimento). Reserva de
horário passa sempre por `sp_ReservarHorario`.

Motivo: LGPD, mover tenants entre bancos sem colisão e evitar overbooking por concorrência.

## Restrições de segurança e de produto

- ASP.NET Core MVC (.NET 10), EF Core 10 e SQL Server. Trocar algo desta lista pede um ADR.
- Autorização por políticas nomeadas da matriz em `docs/permissoes.md`; nada de checagem solta de papel.
- OWASP Top 10: HTTPS, cookies `Secure`/`HttpOnly`/`SameSite`, antiforgery em todo formulário,
  limite de tentativas no login e nas páginas públicas.
- Textos de tela em pt-BR, revisados com a skill de humanização. Telas seguem o `DESIGN.md` e o
  contraste WCAG 2.1 AA, conferido por teste.
- Celular primeiro: o painel e a página pública são usados principalmente no celular.

## Fluxo de trabalho

- Cada mudança nasce de um card do GitHub Project. Card de 5 pontos ou mais tem spec em `specs/` antes
  do código (`/speckit-specify`, `/speckit-clarify` quando houver dúvida, `/speckit-plan`,
  `/speckit-tasks`). A pasta da spec usa o número do card: `specs/040-login-por-tenant/`.
- Branch `tipo/NUMERO-descricao`, commits em Conventional Commits e PR com `Card: #NUMERO`. O merge na
  `main` exige PR e os checks verdes; quem fecha o card é o QA.
- Antes de pedir revisão: build sem avisos, testes passando e, em telas, conferência no navegador.

## Governance

Esta constituição vale acima de preferências individuais. Toda spec e todo plano passam pela checagem
de constituição do `/speckit-plan`; desvio precisa de justificativa escrita no plano e aprovação do dono
do produto. Mudanças nesta constituição entram por PR, junto com o `AGENTS.md` quando a regra também
estiver lá, e seguem versionamento semântico: MAJOR quando um princípio sai ou muda de sentido, MINOR
quando um princípio ou seção entra, PATCH para redação.

**Version**: 1.2.0 | **Ratified**: 2026-11-28 | **Last Amended**: 2026-11-28
