# Tasks: Cadastro público do estabelecimento

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/rotas.md](contracts/rotas.md)
**Tests**: obrigatórios (constituição, princípio III). Em cada história, os testes vêm antes e precisam falhar primeiro.

## Phase 1: Setup

- [x] T001 Seção `LimiteDeCadastros` (`PermitidosPorJanela: 5`, `Janela: 01:00:00`) em `src/SaasEstetica.Web/appsettings.json`, e limite alto por padrão na `AplicacaoDeTeste` (`tests/SaasEstetica.IntegrationTests/Infraestrutura/AplicacaoDeTeste.cs`), para não atrapalhar os outros cenários

## Phase 2: Foundational (bloqueia todas as histórias)

- [x] T002 [P] Testes unitários de `EnderecoDoEstabelecimento` (sugestão com acentos, símbolos, hífens repetidos e corte em 60; formato de 3 a 60 caracteres `[a-z0-9]` com hífen só entre eles; reservados) em `tests/SaasEstetica.UnitTests/Domain/EnderecoDoEstabelecimentoTests.cs`
- [x] T003 [P] Testes unitários de `Celular.Normalizar` (máscara, +55, 11 dígitos, DDD sem zero, começa por 9, fixo recusado) em `tests/SaasEstetica.UnitTests/Domain/CelularTests.cs`
- [x] T004 [P] Testes unitários de `Assinatura.IniciarTeste` (situação `EmTeste`, fim = início + 14 dias) e de `AceiteDeDocumento` em `tests/SaasEstetica.UnitTests/Domain/AssinaturaTests.cs`
- [x] T005 [P] `EnderecoDoEstabelecimento` em `src/SaasEstetica.Domain/Tenants/EnderecoDoEstabelecimento.cs` e `Celular` em `src/SaasEstetica.Domain/Comum/Celular.cs`
- [x] T006 [P] `Assinatura` (`ITenantOwned`; `Situacao` `EmTeste = 1`; `TesteComecaEm`, `TesteTerminaEm`) em `src/SaasEstetica.Domain/Assinaturas/` e `AceiteDeDocumento` (`ITenantOwned`; `UsuarioId`; `Documento` `TermosDeUso = 1`, `PoliticaDePrivacidade = 2`; `Versao`; `AceitoEm`) em `src/SaasEstetica.Domain/Documentos/`
- [x] T007 Exemplos de `Assinatura` e `AceiteDeDocumento` em `tests/SaasEstetica.IntegrationTests/Isolamento/ExemplosDeIsolamento.cs` (as regras de isolamento falham até o T009)
- [x] T008 `Usuario` ganha `Nome` (`nvarchar(100)`, obrigatório) e `ConfirmacaoDeEmailEnviadaEm` (`datetimeoffset` nulo) e deixa de nascer confirmado; contas de teste e exemplos confirmam de forma explícita, em `src/SaasEstetica.Infrastructure/Identidade/Usuario.cs` e `Configuracoes.cs`
- [x] T009 Configurações de `Assinatura` (índice único `(TenantId)`) e `AceiteDeDocumento` (`Versao` `varchar(20)`, FK `UsuarioId` sem cascata, índice único `(TenantId, UsuarioId, Documento, Versao)`) em `src/SaasEstetica.Infrastructure/Persistencia/Configuracoes/` e `DbSet`s no `SaasEsteticaDbContext`
- [x] T010 Migration `CadastroPublico` (colunas em `Usuarios` com padrão vazio retirado em seguida, tabelas novas, `EXEC seguranca.sp_AtualizarPoliticaTenant` no fim e o inverso no `Down`) em `src/SaasEstetica.Infrastructure/Persistencia/Migrations/`
- [x] T011 Seed: nome da dona e assinatura em teste do Studio Demonstração em `database/seed/demonstracao.sql` (o `SeedTests` confere)
- [x] T012 `IDefinicaoDoTenant` em `src/SaasEstetica.Application/Tenancy/` e registro da `TenantDaRequisicao` como implementação em `src/SaasEstetica.Web/Program.cs`
- [x] T013 `FalhaNoEnvioDeEmailException` em `src/SaasEstetica.Application/Acesso/` e `EnvioDeEmailSmtp` embrulhando os erros do MailKit e de rede, com o log 2001 sem o destinatário, em `src/SaasEstetica.Infrastructure/Email/EnvioDeEmailSmtp.cs`; a `CaixaDeEmailFalsa` ganha o modo de falha

**Checkpoint**: build, regras de isolamento, chave da empresa, migrations e seed passam com as tabelas novas.

## Phase 3: User Story 1 - Criar a conta do meu espaço (P1) 🎯 MVP

- [x] T014 [P] [US1] Testes unitários de `CadastrarEstabelecimento` com portas falsas (cada mensagem de campo de [contracts/rotas.md](contracts/rotas.md), aceite obrigatório, endereço vazio usa a sugestão, e-mail enviado depois do cadastro, falha no envio não desfaz) em `tests/SaasEstetica.UnitTests/Cadastro/CadastrarEstabelecimentoTests.cs`
- [x] T015 [P] [US1] Testes de aceitação US1 (cenários 1 a 5: tenant em Teste, conta Dono não confirmada com nome e celular, assinatura de 14 dias, dois aceites com versão e data, página "Confirme seu e-mail", erros no campo sem gravar nada, senha não volta) em `tests/SaasEstetica.IntegrationTests/Cadastro/CriarContaTests.cs`
- [x] T016 [P] [US1] Testes de tudo ou nada (trigger no banco de teste faz o último `INSERT` falhar e nada sobra) e de falha no envio do e-mail (cadastro continua e a página aparece) em `tests/SaasEstetica.IntegrationTests/Cadastro/TransacaoDoCadastroTests.cs`
- [x] T017 [US1] `DocumentosLegais` (versão `0.1`, 28/11/2026) em `src/SaasEstetica.Application/Documentos/DocumentosLegais.cs`
- [x] T018 [US1] Caso de uso `CadastrarEstabelecimento`, porta `ICadastroDeEstabelecimentos` e `EmailDeConfirmacao` (texto do contrato) em `src/SaasEstetica.Application/Cadastro/` e `src/SaasEstetica.Application/Acesso/`; `IEnderecosDoProduto.ConfirmarEmail` em `src/SaasEstetica.Application/Acesso/Portas.cs` e `src/SaasEstetica.Web/Acesso/EnderecosDoProduto.cs`
- [x] T019 [US1] `CadastroDeEstabelecimentos` (escopo próprio, `IDefinicaoDoTenant`, validação da senha antes da transação, transação com tenant, dona, assinatura e aceites, log 1009) em `src/SaasEstetica.Infrastructure/Cadastro/CadastroDeEstabelecimentos.cs` e registro em `ServicosDaInfraestrutura.cs`
- [x] T020 [US1] Provedor `ConfirmacaoDeEmailTokenProvider` de 48 horas registrado como `Tokens.EmailConfirmationTokenProvider` em `src/SaasEstetica.Infrastructure/Identidade/`
- [x] T021 [US1] `CadastroController` (`GET/POST /cadastro`, `GET /cadastro/confirme-seu-email`) e modelo do formulário em `src/SaasEstetica.Web/Controllers/CadastroController.cs` e `src/SaasEstetica.Web/Models/Cadastro/`
- [x] T022 [US1] Views do cadastro e da confirmação (prefixo do endereço com o domínio do produto, aceite com links para os documentos) em `src/SaasEstetica.Web/Views/Cadastro/`, seguindo o `DESIGN.md`
- [x] T023 [US1] `DocumentosController` (`/termos`, `/privacidade`) e as views com o texto provisório, a versão, a data e o aviso de revisão em `src/SaasEstetica.Web/Controllers/DocumentosController.cs` e `src/SaasEstetica.Web/Views/Documentos/`
- [x] T024 [US1] Links para `/cadastro` em `src/SaasEstetica.Web/Views/Entrar/Index.cshtml` e `src/SaasEstetica.Web/Views/Home/Index.cshtml`

**Checkpoint**: a dona cria a conta e tudo é gravado numa transação só.

## Phase 4: User Story 2 - Escolher um endereço válido e livre (P1)

- [x] T025 [P] [US2] Testes de aceitação US2 (cenários 1 a 5: em uso, fora do formato, reservado, corrida com dois cadastros simultâneos, vazio usa a sugestão) em `tests/SaasEstetica.IntegrationTests/Cadastro/EnderecoTests.cs`
- [x] T026 [P] [US2] Teste que lê as rotas da aplicação e as pastas da raiz do `wwwroot` e exige cada primeiro trecho na lista reservada, em `tests/SaasEstetica.IntegrationTests/Cadastro/EnderecosReservadosTests.cs`
- [x] T027 [P] [US2] Teste do limite de 5 cadastros por hora por IP (com limite baixo) e da página 429 em `tests/SaasEstetica.IntegrationTests/Cadastro/LimiteDeCadastrosTests.cs`
- [x] T028 [US2] Corrida no endereço: `CadastroDeEstabelecimentos` trata o erro 2601/2627 do índice do slug como endereço em uso, em `src/SaasEstetica.Infrastructure/Cadastro/CadastroDeEstabelecimentos.cs`
- [x] T029 [US2] Limitador `cadastro` por `RemoteIpAddress` em `src/SaasEstetica.Web/Acesso/LimiteDeCadastros.cs`, `UseRateLimiter` em `Program.cs`, `[EnableRateLimiting]` no `POST /cadastro` e a mensagem do 429 em `src/SaasEstetica.Web/Views/Home/Status.cshtml`
- [x] T030 [US2] Sugestão do endereço enquanto a dona digita em `src/SaasEstetica.Web/wwwroot/js/cadastro.js`

**Checkpoint**: nenhum endereço repetido, fora do formato ou reservado entra, nem na corrida.

## Phase 5: User Story 3 - Confirmar o e-mail e entrar no painel (P1)

- [x] T031 [P] [US3] Testes unitários de `Entrar` (conta sem confirmação pede link novo e mostra a mensagem) e de `ConfirmarEmail` em `tests/SaasEstetica.UnitTests/Acesso/`
- [x] T032 [P] [US3] Testes de aceitação US3 (cenários 1 a 6: e-mail com link de 48 h, login recusado com a senha certa e link novo, senha errada com a mensagem de sempre e contando para o bloqueio, reenvio no máximo a cada 5 minutos, link confirma e leva ao login com aviso, login abre o painel, link vencido, alterado ou de outro estabelecimento, link usado de novo) em `tests/SaasEstetica.IntegrationTests/Cadastro/ConfirmacaoDoEmailTests.cs`
- [x] T033 [P] [US3] Teste de que a senha nova pelo link de recuperação confirma o e-mail, em `tests/SaasEstetica.IntegrationTests/Cadastro/ConfirmacaoDoEmailTests.cs`
- [x] T034 [US3] `ContasDaEquipe`: login com `CheckPasswordSignInAsync` + `SignInAsync` e `EmailNaoConfirmado` (log 1011), `PedirConfirmacaoAsync` com intervalo de 5 minutos, `ConfirmarEmailAsync` (log 1010) e `RedefinirSenhaAsync` confirmando o e-mail, em `src/SaasEstetica.Infrastructure/Identidade/ContasDaEquipe.cs` e `src/SaasEstetica.Application/Acesso/Portas.cs`
- [x] T035 [US3] Casos de uso `Entrar` (mensagem e reenvio) e `ConfirmarEmail` em `src/SaasEstetica.Application/Acesso/`
- [x] T036 [US3] `GET /{slug}/painel/confirmar-email` e a view do link que não vale em `src/SaasEstetica.Web/Areas/Publico/Controllers/AcessoDaEquipeController.cs` e `src/SaasEstetica.Web/Areas/Publico/Views/AcessoDaEquipe/`

**Checkpoint**: conta sem confirmação não abre o painel; o link confirma e o login funciona.

## Phase 6: Polish & Cross-Cutting Concerns

- [ ] T037 Revisar os textos das telas e do e-mail com a skill de humanização e as telas novas com a skill de design
- [ ] T038 [P] Atualizar `docs/arquitetura.md` (cadastro e escopo do tenant novo), `README.md` (como criar uma conta local) e `AGENTS.md` se alguma regra mudar
- [ ] T039 Teste de mutação nas regras novas (endereço, celular, transação, confirmação, limite) e conferência de que cada teste falha pelo motivo certo
- [ ] T040 `dotnet build` sem avisos, `dotnet test --filter "Category!=E2E"` e o [quickstart](quickstart.md) no navegador, com capturas no celular

## Dependencies & Execution Order

- Phase 1 e Phase 2 vêm antes de tudo. Dentro da Phase 2, T002 a T004 (testes) antes de T005 e T006; T007 antes de T009; T008 e T009 antes de T010.
- US1 (Phase 3) é o MVP. US2 e US3 dependem dela: usam o formulário e a porta do cadastro. US2 e US3 são independentes entre si.
- Phase 6 por último.

## Parallel Example

```text
Phase 2: T002, T003 e T004 juntos; depois T005 e T006 juntos.
US1: T014, T015 e T016 juntos (testes), depois T017 a T024.
US2 e US3: T025 a T027 e T031 a T033 juntos, em branches de trabalho diferentes se houver mais de uma pessoa.
```

## Implementation Strategy

1. Setup e Foundational: o modelo novo passa nas regras de isolamento.
2. US1: cadastro de ponta a ponta com o caminho feliz e a transação. Já dá para demonstrar.
3. US2: endereço à prova de colisão e de abuso.
4. US3: confirmação do e-mail fecha o fluxo do card.
5. Polish e PR pronto para revisão.
