# SaaS Estética

Sistema por assinatura para clínicas de estética, studios de beleza e profissionais autônomos organizarem agenda, clientes e serviços, com agendamento online pela própria cliente.

- **Assinatura** com 1 profissional incluído e valor extra por profissional agendável
- **Multitenant** em banco único, isolado por `TenantId`, com saída planejada para banco dedicado
- **ASP.NET Core MVC (.NET 10)**, Clean Architecture e SQL Server

## Documentação

| Documento | Conteúdo |
|---|---|
| [PRD](docs/PRD.md) | Problema, personas, modelo de negócio, escopo, requisitos e métricas |
| [Referência de mercado](docs/mercado.md) | Concorrentes, preços, funcionalidades, LGPD e cobrança recorrente |
| [Arquitetura](docs/arquitetura.md) | Camadas, multitenancy, modelo de domínio, segurança e deploy |
| [ADRs](docs/adr/) | Decisões técnicas registradas |
| [Fluxo de trabalho](docs/fluxo-de-trabalho.md) | Colunas do quadro, Definition of Ready/Done, branches, PRs e automação |
| [Skills e agentes de IA](docs/ia/skills-e-agentes.md) | O que usar do radar em cada etapa |
| [Backlog](docs/backlog/backlog.yml) | 18 épicos e 91 cards com critérios de aceite, que viram issues no GitHub |
| [Guia para agentes](AGENTS.md) | Regras do código para pessoas e agentes de IA |

## Estrutura

```
src/      Domain · Application · Infrastructure · Web (MVC)
tests/    UnitTests · IntegrationTests · E2E (Playwright)
docs/     PRD, arquitetura, ADRs, fluxo, backlog
scripts/  automações do GitHub (backlog → cards, status do quadro)
.github/  CI, CodeQL, revisão de dependências, padrão de PR, templates
```

## Rodando localmente

Pré-requisitos: .NET SDK 10 e Docker.

```bash
dotnet build SaasEstetica.slnx
dotnet test SaasEstetica.slnx --filter "Category!=E2E"
dotnet run --project src/SaasEstetica.Web
```

O ambiente com SQL Server e Mailpit via Docker Compose chega no card E01-03.

## Workflows

| Workflow | Quando roda | O que faz |
|---|---|---|
| CI | Push na `main` e PRs | Build, testes e cobertura |
| CodeQL | Push, PRs e semanal | Análise de segurança do C# e dos workflows |
| Revisão de dependências | PRs | Bloqueia pacote com vulnerabilidade alta |
| Padrão do PR | PRs | Título em Conventional Commits e ligação com card |
| Backlog → GitHub | Manual ou mudança no backlog | Cria labels, marcos, cards e o Project |
| Automação do quadro | Issues e PRs | Move os cards entre as colunas |
