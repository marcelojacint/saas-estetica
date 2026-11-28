# Implementation Plan: Login, logout e recuperação de senha por estabelecimento

**Branch**: `feat/40-login-por-tenant` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/040-login-por-tenant/spec.md`

## Summary

A equipe de cada estabelecimento entra no painel pelo endereço do estabelecimento
(`/{slug}/painel/entrar`), sai e recupera a senha por um link de 1 hora. O ASP.NET Core Identity faz o
trabalho pesado (hash, bloqueio, tokens), montado sobre o `SaasEsteticaDbContext` com todas as tabelas
dele isoladas por tenant. A regra de negócio fica em quatro casos de uso na Application; a Web só
recebe e mostra. Decisões em [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10
**Primary Dependencies**: ASP.NET Core MVC 10, ASP.NET Core Identity com EF Core 10 (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15), MailKit 4.18.2
**Storage**: SQL Server; tabelas `Usuarios`, `ClaimsDeUsuario`, `LoginsDeUsuario`, `TokensDeUsuario`, todas com `TenantId` e RLS
**Testing**: xUnit; testes de integração com `WebApplicationFactory` e SQL Server do Testcontainers; unitários para os casos de uso com portas falsas
**Target Platform**: aplicação web em Linux (Azure App Service em homologação e produção)
**Project Type**: web (monólito MVC em Clean Architecture)
**Performance Goals**: login em menos de 500 ms no p95 (PRD, seção 8); conferência do carimbo no painel por chave primária
**Constraints**: isolamento de tenant em todas as tabelas novas; nenhum e-mail ou senha em log; cookie `Secure`, `HttpOnly`, `SameSite=Lax`
**Scale/Scope**: 200 estabelecimentos ativos e poucas contas por estabelecimento no piloto; 6 páginas novas

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio | Antes da pesquisa | Depois do desenho |
|---|---|---|
| I. Isolamento de tenant | O login precisa achar a conta sem tenant conhecido? Resolvido no esclarecimento: o tenant vem do slug da URL | ✅ As quatro tabelas do Identity são `ITenantOwned`; índices únicos começam por `TenantId`; a migration chama `sp_AtualizarPoliticaTenant`; os exemplos entram em `ExemplosDeIsolamento`; o carimbo é conferido depois do tenant definido (R4) |
| II. Camadas | ✅ | ✅ Casos de uso na Application; Identity na Infrastructure; a Web não conhece `Usuario` nem `DbContext`. A Infrastructure ganha referência ao ASP.NET Core (ver Complexity Tracking) |
| III. Testes primeiro, contra dependências reais | ✅ | ✅ Cada cenário de aceitação vira teste de integração com a aplicação e o SQL Server reais; casos de uso com teste unitário |
| IV. Notificação, não exceção | ✅ | ✅ Senha errada, bloqueio, link vencido e senha fora da regra voltam como `Notificacao`; violação de isolamento continua exceção |
| V. Dados com cuidado | ⚠️ Conta de demonstração precisaria de senha no seed | ✅ O seed cria a conta sem senha (R11); logs só com ids |

## Project Structure

### Documentation (this feature)

```text
specs/040-login-por-tenant/
├── spec.md
├── plan.md              # este arquivo
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/rotas.md   # Phase 1
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── SaasEstetica.Application/
│   ├── Comum/Resultado.cs                    # Resultado e Notificacao
│   └── Acesso/                               # Entrar, Sair, PedirRecuperacaoDeSenha, RedefinirSenha,
│                                             # IContasDaEquipe, IEnvioDeEmail, IEnderecosDoProduto
├── SaasEstetica.Infrastructure/
│   ├── Identidade/                           # Usuario e auxiliares, configurações, ContasDaEquipe,
│   │                                         # fábrica de claims, validador de senha
│   ├── Email/EnvioDeEmailSmtp.cs
│   └── Persistencia/Migrations/*_Identidade.cs
└── SaasEstetica.Web/
    ├── Controllers/EntrarController.cs       # /entrar
    ├── Areas/Publico/Controllers/AcessoDaEquipeController.cs   # /{slug}/painel/...
    ├── Areas/Painel/Controllers/InicioController.cs            # /painel, /painel/sair
    ├── Acesso/EnderecosDoProduto.cs
    └── Tenancy/ResolucaoDeTenantFilter.cs    # confere o carimbo no painel
tests/
├── SaasEstetica.UnitTests/Acesso/            # casos de uso com portas falsas
└── SaasEstetica.IntegrationTests/
    ├── Acesso/                               # cenários de aceitação da spec
    └── Isolamento/ExemplosDeIsolamento.cs    # exemplos das tabelas do Identity
database/seed/demonstracao.sql                # conta de demonstração sem senha
```

**Structure Decision**: segue a estrutura que já existe (Clean Architecture em quatro projetos); a área
`Painel` nasce aqui com a página inicial mínima.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| `SaasEsteticaDbContext` passa a herdar de `IdentityUserContext` | O `UserStore` do Identity precisa das tabelas no mesmo contexto que aplica o filtro e a RLS | Um contexto só para o Identity duplicaria a configuração de isolamento e as conexões |
| Infrastructure referencia `Microsoft.AspNetCore.App` | `SignInManager` (cookie de login) só existe no ASP.NET Core | Deixar o `SignInManager` na Web obrigaria a Web a conhecer o `Usuario` da Infrastructure |
| Validador de carimbo do Identity desligado; conferência no filtro do painel | O validador padrão roda antes do tenant existir e derrubaria todas as sessões | Definir o tenant no evento do cookie quebraria a área pública, onde o tenant vem do slug |
