# Arquitetura

Visão técnica do [PRD](PRD.md). As decisões estão registradas em [`adr/`](adr/).

## 1. Visão geral

```mermaid
flowchart LR
    subgraph Usuarios
        C[Cliente final<br/>celular]
        E[Equipe da estética<br/>painel]
        P[Admin da plataforma]
    end
    subgraph App["ASP.NET Core MVC (.NET 10)"]
        W[Web<br/>Areas: Publico, Cliente, Painel, Plataforma]
        A[Application<br/>casos de uso + Notification]
        D[Domain<br/>entidades e regras]
        I[Infrastructure<br/>EF Core, Dapper, Asaas, e-mail]
        BG[Workers<br/>outbox, lembretes, cobrança]
    end
    DB[(SQL Server<br/>banco único)]
    GW[Asaas]
    MAIL[Provedor de e-mail]
    WA[WhatsApp Cloud API<br/>Fase 2]

    C --> W
    E --> W
    P --> W
    W --> A --> D
    A --> I
    I --> DB
    I --> GW
    GW -- webhooks --> W
    BG --> I
    I --> MAIL
    I -.-> WA
```

Monólito modular: um único deploy, com módulos bem separados dentro de cada camada (Agenda, Clientes, Catálogo, Equipe, Assinatura, Plataforma). Assim fica simples de operar com time pequeno e pronto para extrair um módulo depois, se for preciso.

## 2. Estrutura da solução

```
SaasEstetica.slnx
├── src/
│   ├── SaasEstetica.Domain/           # Entidades, value objects, regras, Notification Pattern
│   ├── SaasEstetica.Application/      # Casos de uso, DTOs, interfaces (portas), validações
│   ├── SaasEstetica.Infrastructure/   # EF Core, Dapper, migrations, procedures, Asaas, e-mail, tenancy
│   └── SaasEstetica.Web/              # MVC: Controllers, Views, Areas, middlewares, webhooks
├── tests/
│   ├── SaasEstetica.UnitTests/        # Domain e Application (xUnit)
│   ├── SaasEstetica.IntegrationTests/ # Banco real via Testcontainers, isolamento de tenant, procedures
│   └── SaasEstetica.E2E/              # Playwright .NET + NUnit, fluxos J1–J3 do PRD
├── database/                          # Scripts SQL versionados: RLS, procedures, seeds
└── docs/
```

**Regra de dependência**: `Web → Application → Domain` e `Infrastructure → Application/Domain`. O Domain não referencia nada. A Application define interfaces (`IAgendamentoRepository`, `IGatewayPagamento`, `ITenantContext`) que a Infrastructure implementa. A Web referencia a Infrastructure só para registrar os serviços na injeção de dependência e não acessa o `DbContext` direto. O teste `tests/SaasEstetica.UnitTests/Arquitetura` confere essas referências no `dotnet test` local e no CI.

### Áreas do MVC

| Área | Rota | Quem acessa | Tenant vem de |
|---|---|---|---|
| `Publico` | `/{slug}` | Qualquer pessoa | Slug da URL |
| `Cliente` | `/{slug}/minha-conta` | Cliente logada | Slug + claim (devem coincidir) |
| `Painel` | `/painel/...` | Dono, Recepção, Profissional | Claim `tenant_id` |
| `Plataforma` | `/plataforma/...` | Admin da plataforma | Sem tenant; acesso explícito e auditado |
| Webhooks | `/webhooks/asaas` | Gateway | Identificador externo da assinatura |
| (nenhuma) | `/cadastro`, `/entrar`, `/termos`, `/privacidade` | Qualquer pessoa | Nenhum; o cadastro cria o tenant (abaixo) |

O `ResolucaoDeTenantFilter` (Web) faz essa resolução antes de cada action e preenche o `ITenantContext` da requisição. O login da equipe fica no endereço do estabelecimento (`/{slug}/painel/entrar`, área pública), então a busca da conta já roda isolada; `/entrar` pergunta o endereço e encaminha. No painel, o filtro também confere o carimbo de segurança da conta logo depois de definir o tenant: o validador padrão do Identity roda antes de o tenant existir e não acharia a conta. Detalhes em [`specs/040-login-por-tenant/`](../specs/040-login-por-tenant/). Na área pública, slug inexistente dá 404 e estabelecimento suspenso ou cancelado mostra uma página neutra. No painel, sem claim `tenant_id` válida, a resposta é 403.

O **cadastro público** (`/cadastro`) é o único lugar que grava dados de um estabelecimento sem tenant na requisição, porque é ele que cria o tenant. O `Tenant` ganha o Id na aplicação, e a gravação roda num escopo de DI próprio: a Infrastructure define o tenant novo nesse escopo por `IDefinicaoDoTenant` (que a `TenantDaRequisicao` implementa e que recusa trocar um tenant já definido) e só depois abre a transação. Assim, a conta da dona, a assinatura de teste e os aceites dos termos passam pelas três barreiras como qualquer outro dado, e a requisição do cadastro continua sem tenant. A dona só entra no painel depois de confirmar o e-mail. Detalhes em [`specs/037-cadastro-publico/`](../specs/037-cadastro-publico/).

## 3. Multitenancy

### 3.1 Modelo
**Um único banco**, esquema compartilhado, coluna `TenantId` (`uniqueidentifier`) em toda tabela de dados de estabelecimento. A empresa que assina (`Tenants`) é a raiz: toda entidade `ITenantOwned` tem chave estrangeira de `TenantId` para `Tenants.Id`, criada por convenção, sem exclusão em cascata. Não há banco dedicado por tenant. Decisões no [ADR 0002](adr/0002-multitenancy-banco-unico.md) e no [ADR 0005](adr/0005-banco-unico-sem-banco-dedicado.md).

### 3.2 Catálogo de tenants

```
Tenants
  Id                uniqueidentifier PK
  Slug              varchar(60)  UNIQUE
  Nome              nvarchar(120)
  Status            tinyint      -- Teste, Ativo, Restrito, Suspenso, Cancelado
  Fuso              varchar(50)  -- 'America/Sao_Paulo'
  CriadoEm          datetimeoffset
```

O catálogo é global: não tem `TenantId` e fica fora do filtro de tenant e da RLS. As outras tabelas apontam para ele.

### 3.3 Barreiras de isolamento

1. **Filtro global do EF Core**: toda entidade que implementa `ITenantOwned` recebe o filtro de consulta nomeado `"Tenant"` (`SaasEsteticaDbContext.FiltroDoTenant`), aplicado por convenção no fim do `OnModelCreating`. Sem tenant na requisição, a consulta não devolve nada. O filtro vale também para `ExecuteUpdate` e `ExecuteDelete`. Só código da Plataforma pode ignorá-lo, e só ele: `IgnoreQueryFilters([SaasEsteticaDbContext.FiltroDoTenant])`, em pastas chamadas `Plataforma`. O teste de arquitetura `Filtro_de_tenant_so_e_ignorado_em_codigo_da_Plataforma` falha se aparecer em outro lugar.
2. **Interceptador de gravação** (`TenantInterceptor`): preenche `TenantId` em inserts e recusa gravar sem tenant, em outro tenant ou trocando o `TenantId`. A recusa vira `ViolacaoDeIsolamentoException` e um log de erro na categoria `SaasEstetica.Seguranca` (evento 1001), só com ids. `ExecuteUpdate` e `ExecuteDelete` não passam pelo interceptador; ali valem o filtro e a RLS.
3. **Row-Level Security no SQL Server** (`SessaoDoTenantInterceptor`): ao abrir a conexão, o interceptador executa `sp_set_session_context` com o `TenantId` da requisição e `@read_only = 1`, então ninguém troca o tenant no meio da sessão. A política `seguranca.PoliticaTenant` usa a função `seguranca.fn_PredicadoTenant` e põe em toda tabela com `TenantId` três predicados: FILTER (só enxerga o tenant da sessão), BLOCK AFTER INSERT (não inclui em outro tenant) e BLOCK AFTER UPDATE (não move linha para outro tenant). Isso protege também Dapper, procedures e qualquer SQL manual, desde que usem a conexão do `DbContext`; uma conexão aberta por fora não tem tenant na sessão e não enxerga nada. O pool de conexões zera a sessão antes de reaproveitar a conexão.

A política não é escrita à mão: o procedimento `seguranca.sp_AtualizarPoliticaTenant` a recria a partir das tabelas que têm a coluna `TenantId`. A migration que cria uma tabela de estabelecimento termina com `EXEC seguranca.sp_AtualizarPoliticaTenant`, e o teste `Migrations_deixam_toda_tabela_com_TenantId_na_politica` falha se alguém esquecer. Os scripts estão em [`database/seguranca/`](../database/seguranca/).

**Acesso da Plataforma.** Na área Plataforma, o código pede o acesso de forma explícita com `IAcessoDaPlataforma.Habilitar(motivo)`. O pedido fica no log de segurança (categoria `SaasEstetica.Seguranca`, evento 1002) com o usuário e o motivo, e a sessão do banco passa a ter a flag `Plataforma`, que libera todas as linhas na RLS. Fora da área, `Habilitar` lança `ViolacaoDeIsolamentoException`. O filtro do EF continua valendo até o código da Plataforma ignorá-lo, e o `TenantInterceptor` ainda recusa gravações sem tenant. A trilha de auditoria em banco chega no card E12-04.

**Testes obrigatórios** (`tests/SaasEstetica.IntegrationTests/Isolamento`), que rodam no CI de todo PR:
- **Regras no modelo do EF**: toda entidade com `TenantId` implementa `ITenantOwned` (senão ficaria sem filtro e sem interceptador); toda `ITenantOwned` tem o filtro `"Tenant"`; índices únicos e chaves alternativas começam por `TenantId`; toda `ITenantOwned` tem exemplo em `ExemplosDeIsolamento`. Modelos com essas falhas de propósito provam que cada regra pega o erro.
- **Isolamento por entidade**: cada `ITenantOwned` é descoberta por reflexão; o teste grava o exemplo dela nos tenants A e B e confere que A não enxerga B pelo EF e por SQL direto. Cada barreira é testada sozinha: o teste pelo EF roda num banco sem RLS, e só o teste por SQL liga a RLS.

### 3.4 Chaves e índices
- `Id` em `Guid` gerado na aplicação (`Guid.CreateVersion7()`), único em qualquer banco. Isso permite exportar ou restaurar os dados de um estabelecimento sem colisão nem renumeração.
- Toda tabela do estabelecimento tem chave estrangeira de `TenantId` para `Tenants.Id` (convenção no `SaasEsteticaDbContext`, conferida pelo teste `Toda_entidade_do_tenant_aponta_para_a_empresa`).
- Atenção: o SQL Server ordena `uniqueidentifier` por um critério próprio, então o GUID v7 não chega a ser sequencial para ele. Nas tabelas grandes (Agendamentos), o índice clusterizado fica em `(TenantId, Inicio)` e a PK `Id` como não clusterizada.
- Índices únicos sempre compostos com o tenant: `UNIQUE (TenantId, NormalizedEmail)`, `UNIQUE (TenantId, Telefone)` e assim por diante.

### 3.5 Restauração de um único estabelecimento (Fase 3)
Com banco único, desfazer um erro num estabelecimento sem afetar os outros é: restaurar o backup num banco temporário, copiar só as linhas `WHERE TenantId = @id` (na ordem das chaves estrangeiras) e validar contagens. O runbook é o card #114.

## 4. Modelo de domínio (MVP)

```mermaid
erDiagram
    TENANT ||--|| ASSINATURA : possui
    PLANO ||--o{ ASSINATURA : define
    ASSINATURA ||--o{ FATURA : gera
    TENANT ||--o{ USUARIO : tem
    TENANT ||--o{ PROFISSIONAL : emprega
    PROFISSIONAL ||--o{ JORNADA : trabalha
    PROFISSIONAL ||--o{ AUSENCIA : bloqueia
    TENANT ||--o{ CATEGORIA : organiza
    CATEGORIA ||--o{ SERVICO : agrupa
    PROFISSIONAL }o--o{ SERVICO : executa
    TENANT ||--o{ CLIENTE : atende
    CLIENTE ||--o{ CONSENTIMENTO : registra
    CLIENTE ||--o{ AGENDAMENTO : marca
    PROFISSIONAL ||--o{ AGENDAMENTO : atende
    SERVICO ||--o{ AGENDAMENTO : referencia
    AGENDAMENTO ||--o{ HISTORICO_STATUS : muda
```

Entidades e regras de destaque:
- **Agendamento**: `Inicio`/`Fim` em `datetimeoffset` (UTC), `Status`, `Origem` (Painel ou Online), `ValorPrevisto` copiado do serviço no momento da marcação, `CanceladoPor` e `MotivoCancelamento`.
- **Disponibilidade** = jornada do profissional − ausências − bloqueios − agendamentos ativos, quebrada na grade do tenant e filtrada pela duração do serviço mais o intervalo de preparo. Calculada no Application (`CalculadoraDisponibilidade`) e testada a fundo com testes unitários.
- **Reserva**: `dbo.sp_ReservarHorario` com trava e verificação de sobreposição numa única transação (ver PRD 9.4).

## 5. Notification Pattern
Casos de uso retornam `Resultado`/`Resultado<T>` com uma lista de `Notificacao` (chave e mensagem). Regra de negócio violada não lança exceção: vira notificação, que o controller transforma em `ModelState` ou em mensagem na tela. Exceção fica para o que é realmente excepcional (falha de infraestrutura, violação de isolamento).

## 6. Assinatura e cobrança
- `IGatewayPagamento` (Application) com implementação `AsaasGateway` (Infrastructure).
- Valor da assinatura = `Plano.ValorBase + Plano.ValorPorProfissional × max(0, profissionaisAgendaveisAtivos − Plano.ProfissionaisIncluidos)`.
- Webhooks: endpoint autenticado pelo token do Asaas, gravação do evento bruto em `EventosGateway` com chave única pelo id do evento (idempotência), processamento assíncrono que atualiza `Fatura` e o `Status` do tenant.
- Job diário que aplica as regras de inadimplência (PRD 5.4).

## 7. Notificações (outbox)
Casos de uso gravam `MensagensPendentes` na mesma transação da operação. Um `BackgroundService` envia, com nova tentativa e backoff exponencial. Os canais ficam atrás de `ICanalNotificacao` (e-mail no MVP, WhatsApp na Fase 2).

## 8. Segurança
- ASP.NET Core Identity com usuário por tenant, lockout, confirmação de e-mail e 2FA opcional.
- Autorização por políticas nomeadas, nunca por papel solto: a matriz de papéis e políticas está em [`permissoes.md`](permissoes.md) e vem de `Politicas.Matriz` (Web). Cada conta tem um papel por estabelecimento, que vira claim no login.
- Antiforgery em todos os POSTs, rate limiting (`Microsoft.AspNetCore.RateLimiting`) no cadastro público (5 envios por hora por IP, seção `LimiteDeCadastros`), no agendamento público e no login, cabeçalhos de segurança (CSP, HSTS). O limite por IP depende de a aplicação ver o IP de quem acessa: atrás do proxy do App Service, o deploy precisa ligar os forwarded headers.
- Segredos no Azure Key Vault ou nos secrets do ambiente, nunca no repositório.
- CodeQL e revisão de dependências no CI (ver `.github/workflows`).

## 9. Ambientes e deploy

| Ambiente | Uso | Banco |
|---|---|---|
| Local | Desenvolvimento | SQL Server em Docker |
| Homologação | QA dos cards na coluna "Em teste" | Azure SQL (tier baixo) |
| Produção | Clientes | Azure SQL com restauração pontual |

Pipeline: PR → CI (build, testes, CodeQL) → merge na `main` → deploy automático em homologação → QA → tag `v*` → deploy em produção com aprovação manual.
