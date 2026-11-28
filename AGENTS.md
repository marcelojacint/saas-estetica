# Guia para agentes de código (Claude Code, Copilot, Codex…)

Leia antes de mexer no código. Vale para pessoas também.

## Contexto
SaaS multitenant de agendamento e gestão para estéticas. Produto: [`docs/PRD.md`](docs/PRD.md). Arquitetura: [`docs/arquitetura.md`](docs/arquitetura.md). Decisões: [`docs/adr/`](docs/adr/). Fluxo dos cards: [`docs/fluxo-de-trabalho.md`](docs/fluxo-de-trabalho.md).

## Stack
- .NET 10, ASP.NET Core MVC (Razor), C# com `Nullable` habilitado
- Clean Architecture: `Domain` ← `Application` ← `Infrastructure` / `Web`
- SQL Server, EF Core 10 (escrita e consultas comuns) e Dapper (procedures e relatórios)
- Testes: xUnit (unitários e integração com Testcontainers) e Playwright .NET + NUnit (E2E)

## Regras que não se quebram
1. **Isolamento de tenant**
   - Um único banco (ADR 0005): toda entidade de dados de estabelecimento implementa `ITenantOwned`, tem `TenantId` e aponta para a empresa (`Tenants`) por chave estrangeira, criada por convenção.
   - Nunca use `IgnoreQueryFilters()` fora da área `Plataforma`. Lá, ignore só o filtro de tenant (`IgnoreQueryFilters([SaasEsteticaDbContext.FiltroDoTenant])`), em código dentro de uma pasta `Plataforma`; um teste de arquitetura confere.
   - Índices e chaves únicas começam por `TenantId` (o teste confere os índices únicos e as chaves alternativas).
   - Tabela nova entra na política de Row-Level Security: a migration que cria a tabela termina com `EXEC seguranca.sp_AtualizarPoliticaTenant` (teste confere; ver `database/README.md`).
   - SQL manual e Dapper usam a conexão do `DbContext`, que leva o tenant para a sessão do banco.
   - Toda entidade nova precisa passar no teste de isolamento (`tests/SaasEstetica.IntegrationTests/Isolamento`): o teste descobre a entidade sozinho, e você cadastra um exemplo dela em `ExemplosDeIsolamento`.
2. **Dependências entre camadas**: o Domain não referencia nada; a Application só conhece interfaces; a Web não acessa `DbContext` direto.
3. **Notification Pattern**: regra de negócio violada vira `Notificacao` no `Resultado`, não exceção. Exceção só para falha de infraestrutura ou violação de segurança.
4. **Datas** em `DateTimeOffset` UTC no banco; conversão para o fuso do tenant só na apresentação.
5. **IDs** `Guid` gerados na aplicação (`Guid.CreateVersion7()`).
6. **Segredos e dados pessoais** nunca no código, nos logs ou nas mensagens de commit. A exceção é a senha do SQL Server local (`compose.yaml` e `appsettings.Development.json`): ela só vale para o container de desenvolvimento, que escuta em 127.0.0.1, e não pode ser usada em nenhum outro ambiente.
7. **Reserva de horário** passa sempre por `sp_ReservarHorario` (concorrência).

## Convenções
- Linguagem do domínio em português (`Agendamento`, `Profissional`, `Servico`); sufixos técnicos do .NET (`Repository`, `Controller`, `Options`).
- Controllers finos: recebem, chamam o caso de uso e mapeiam o `Resultado` para a view.
- Autorização por política: `[Authorize(Policy = Politicas.X)]`, com a matriz em `docs/permissoes.md`. Nunca `[Authorize(Roles = ...)]` nem `User.IsInRole` solto.
- Um caso de uso por classe na Application (`CriarAgendamento`, `CancelarAgendamento`).
- Textos visíveis para o usuário em pt-BR, revisados com a skill de humanização. Telas novas seguem o `DESIGN.md` e passam pela skill de design.

## Como trabalhar um card
1. Leia o card inteiro e a seção do PRD citada nele.
2. Cards de 5 pontos ou mais: gere a spec com o spec-kit antes de codar (`/speckit-specify`, `/speckit-clarify` se houver dúvida, `/speckit-plan`, `/speckit-tasks`). A pasta usa o número do card (`specs/040-login-por-tenant/`) e os princípios estão em `.specify/memory/constitution.md`.
3. Escreva os testes primeiro (TDD), depois a implementação mínima.
4. Branch `tipo/NUMERO-descricao` e commits em Conventional Commits.
5. Abra o PR com `Card: #NUMERO` (não use `Closes`: o QA fecha o card depois de validar).
6. Antes de pedir revisão: `dotnet build`, `dotnet test --filter "Category!=E2E"` e, em telas, confira no navegador.

## Comandos
```bash
docker compose up -d --wait                           # SQL Server + Mailpit (e-mails em http://localhost:8025)
dotnet build SaasEstetica.slnx
dotnet test SaasEstetica.slnx --filter "Category!=E2E"
dotnet run --project src/SaasEstetica.Web
dotnet tool restore                                   # dotnet ef na versão do repositório
dotnet ef database update --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web
dotnet ef migrations add Nome --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web --output-dir Persistencia/Migrations
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P Dev_SaasEstetica2026 -d SaasEstetica -b -i /dev/stdin < database/seed/demonstracao.sql   # seed local
```

## Skills e agentes recomendados
Ver [`docs/ia/skills-e-agentes.md`](docs/ia/skills-e-agentes.md).
