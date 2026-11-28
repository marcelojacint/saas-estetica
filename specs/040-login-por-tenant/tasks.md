# Tasks: Login, logout e recuperação de senha por estabelecimento

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/rotas.md](contracts/rotas.md)
**Tests**: obrigatórios (constituição, princípio III). Em cada história, os testes vêm antes e precisam falhar primeiro.

## Phase 1: Setup

- [ ] T001 Acrescentar `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 e `MailKit` 4.18.2 em `Directory.Packages.props`, referenciar na Infrastructure e pôr `FrameworkReference` para `Microsoft.AspNetCore.App` em `src/SaasEstetica.Infrastructure/SaasEstetica.Infrastructure.csproj`
- [ ] T002 [P] Acrescentar `Produto:UrlBase` e `Email:Remetente` em `src/SaasEstetica.Web/appsettings.json` e `appsettings.Development.json`

## Phase 2: Foundational (bloqueia todas as histórias)

- [ ] T003 [P] Teste unitário de `Resultado` e `Notificacao` em `tests/SaasEstetica.UnitTests/Comum/ResultadoTests.cs`
- [ ] T004 [P] `Resultado` e `Notificacao` em `src/SaasEstetica.Application/Comum/Resultado.cs`
- [ ] T005 Exemplos das tabelas do Identity (usuário, claim, login, token) em `tests/SaasEstetica.IntegrationTests/Isolamento/ExemplosDeIsolamento.cs` (as regras de isolamento falham até o T006)
- [ ] T006 `Usuario`, `ClaimDoUsuario`, `LoginDoUsuario` e `TokenDoUsuario` (`ITenantOwned`) e as configurações com índices únicos `(TenantId, ...)` em `src/SaasEstetica.Infrastructure/Identidade/`
- [ ] T007 `SaasEsteticaDbContext` herda de `IdentityUserContext<Usuario, Guid, ...>` em `src/SaasEstetica.Infrastructure/Persistencia/SaasEsteticaDbContext.cs`
- [ ] T008 Migration `Identidade` terminando com `EXEC seguranca.sp_AtualizarPoliticaTenant` em `src/SaasEstetica.Infrastructure/Persistencia/Migrations/`
- [ ] T009 Portas `IContasDaEquipe`, `IEnvioDeEmail` e `IEnderecosDoProduto` em `src/SaasEstetica.Application/Acesso/`
- [ ] T010 Registro do Identity (opções de senha, bloqueio, token de 1 h, fábrica de claims com `tenant_id`) em `src/SaasEstetica.Infrastructure/ServicosDaInfraestrutura.cs` e cookie (`Secure`, `HttpOnly`, `Lax`, `/entrar`, validador de carimbo desligado) e antiforgery global em `src/SaasEstetica.Web/Program.cs`
- [ ] T011 `AplicacaoDeTeste` com esquema de autenticação que escolhe entre o cabeçalho de teste e o cookie do Identity, e Mailpit falso para capturar e-mails, em `tests/SaasEstetica.IntegrationTests/Infraestrutura/`

**Checkpoint**: as regras de isolamento e o teste por entidade passam com as tabelas do Identity.

## Phase 3: User Story 1 - Entrar e sair do painel (P1) 🎯 MVP

- [ ] T012 [P] [US1] Testes unitários de `Entrar` e `Sair` (mensagens de recusa e bloqueio) em `tests/SaasEstetica.UnitTests/Acesso/EntrarTests.cs`
- [ ] T013 [P] [US1] Testes de aceitação US1 (cenários 1 a 4, `/entrar`, `returnUrl` só local, painel exige login) em `tests/SaasEstetica.IntegrationTests/Acesso/EntrarESairTests.cs`
- [ ] T014 [US1] Casos de uso `Entrar` e `Sair` em `src/SaasEstetica.Application/Acesso/`
- [ ] T015 [US1] `ContasDaEquipe` (entrar, sair, conferir sessão) com logs 1003, 1004, 1005 e 1008 em `src/SaasEstetica.Infrastructure/Identidade/ContasDaEquipe.cs`
- [ ] T016 [US1] `EntrarController` (`/entrar`) e `AcessoDaEquipeController` (`/{slug}/painel/entrar`) com views no layout público
- [ ] T017 [US1] Área Painel: `InicioController` (`/painel`, `/painel/sair`) com `[Authorize]` e view no layout do painel; item Início do menu aponta para `/painel`
- [ ] T018 [US1] Conferência do carimbo de segurança no `ResolucaoDeTenantFilter` (painel) em `src/SaasEstetica.Web/Tenancy/ResolucaoDeTenantFilter.cs`

**Checkpoint**: US1 funciona sozinha com a conta de demonstração.

## Phase 4: User Story 2 - Recuperar a senha (P1)

- [ ] T019 [P] [US2] Testes unitários de `PedirRecuperacaoDeSenha` e `RedefinirSenha` em `tests/SaasEstetica.UnitTests/Acesso/RecuperacaoDeSenhaTests.cs`
- [ ] T020 [P] [US2] Testes de aceitação US2 (cenários 1 a 5 e sessão derrubada pela troca de senha) em `tests/SaasEstetica.IntegrationTests/Acesso/RecuperacaoDeSenhaTests.cs`
- [ ] T021 [US2] Casos de uso `PedirRecuperacaoDeSenha` e `RedefinirSenha` em `src/SaasEstetica.Application/Acesso/`
- [ ] T022 [US2] Recuperação no `ContasDaEquipe` (gerar token, redefinir, logs 1006 e 1007) e validador "senha diferente do e-mail"
- [ ] T023 [P] [US2] `EnvioDeEmailSmtp` (MailKit) em `src/SaasEstetica.Infrastructure/Email/EnvioDeEmailSmtp.cs`
- [ ] T024 [P] [US2] `EnderecosDoProduto` com `Produto:UrlBase` em `src/SaasEstetica.Web/Acesso/EnderecosDoProduto.cs`
- [ ] T025 [US2] Páginas `esqueci-a-senha` e `nova-senha` no `AcessoDaEquipeController`

## Phase 5: User Story 3 - Bloqueio (P2)

- [ ] T026 [US3] Testes de aceitação US3 (cenários 1 a 4, com relógio controlado para os 15 minutos) em `tests/SaasEstetica.IntegrationTests/Acesso/BloqueioTests.cs`

## Phase 6: User Story 4 - Mesmo e-mail em estabelecimentos diferentes (P2)

- [ ] T027 [US4] Testes de aceitação US4 (cenários 1 a 4) em `tests/SaasEstetica.IntegrationTests/Acesso/MesmoEmailEmEstabelecimentosTests.cs`

## Phase 7: Polish

- [ ] T028 [P] Conta de demonstração sem senha em `database/seed/demonstracao.sql` e teste no `SeedTests`
- [ ] T029 [P] README e AGENTS: primeira senha da conta de demonstração pelo Mailpit; `docs/arquitetura.md`: login por endereço e conferência do carimbo
- [ ] T030 Textos das telas e do e-mail revisados com a skill de humanização; telas conferidas no navegador (390 px e 1440 px)
- [ ] T031 Rodar o quickstart inteiro contra o compose

## Dependencies & Execution Order

- Setup → Foundational → US1 → US2 → (US3 e US4 em qualquer ordem) → Polish.
- US3 e US4 só acrescentam testes: o comportamento vem do Identity configurado no T010 e do isolamento.
- Dentro de cada história: testes (falhando) → casos de uso → Infrastructure → Web.
