# Implementation Plan: Cadastro público do estabelecimento

**Branch**: `feat/37-cadastro-publico` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/037-cadastro-publico/spec.md`

## Summary

A dona cria o estabelecimento sozinha em `/cadastro`. Um caso de uso na Application valida o formulário
(endereço, celular, e-mail, aceite) e chama uma porta da Infrastructure. A porta grava numa transação só o
tenant em Teste, a conta da dona (papel Dono, e-mail não confirmado), a assinatura de teste de 14 dias e os
dois aceites. Depois disso, o caso de uso manda o e-mail de confirmação. O login passa a recusar conta sem
confirmação, e um link de 48 horas confirma o e-mail sem abrir sessão. As regras do endereço (formato e
palavras reservadas) e do celular ficam no Domain. Decisões em [research.md](research.md).

## Technical Context

**Language/Version**: C# 14 / .NET 10
**Primary Dependencies**: ASP.NET Core MVC 10 (com o limitador de requisições embutido), ASP.NET Core Identity com EF Core 10 (10.0.15), MailKit 4.18.2. Nenhum pacote novo.
**Storage**: SQL Server. Duas tabelas novas com `TenantId` e RLS (`Assinaturas`, `AceitesDeDocumentos`) e duas colunas novas em `Usuarios` (`Nome`, `ConfirmacaoDeEmailEnviadaEm`)
**Testing**: xUnit. Unitários para as regras do endereço e do celular, para a assinatura e para os casos de uso com portas falsas. Integração com `WebApplicationFactory` e SQL Server do Testcontainers para os cenários da spec, a transação e a corrida no endereço
**Target Platform**: aplicação web em Linux (Azure App Service em homologação e produção)
**Project Type**: web (monólito MVC em Clean Architecture)
**Performance Goals**: cadastro em menos de 1 s no p95 sem contar o envio do e-mail; o formulário é feito para terminar em menos de 3 minutos no celular (SC-001)
**Constraints**: tudo ou nada no cadastro (FR-011); nenhum e-mail, celular ou senha em log; o link de confirmação não abre sessão; 5 cadastros por hora por IP
**Scale/Scope**: algumas dezenas de cadastros por dia no piloto; 5 páginas novas (cadastro, confirme seu e-mail, termos, privacidade, confirmação do link)

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio | Antes da pesquisa | Depois do desenho |
|---|---|---|
| I. Isolamento de tenant | ⚠️ O cadastro grava dados de um estabelecimento que ainda não existe: de onde vem o tenant? | ✅ O Id do tenant novo é gerado na aplicação, e a gravação roda num escopo de DI próprio que define esse tenant antes de abrir a conexão (R1). As três barreiras valem como em qualquer requisição. As tabelas novas são `ITenantOwned`, com índices únicos começando por `TenantId`, migration terminando em `sp_AtualizarPoliticaTenant` e exemplos em `ExemplosDeIsolamento` |
| II. Camadas | ✅ | ✅ Regras do endereço, do celular e da assinatura no Domain; casos de uso e portas na Application; Identity, transação e SMTP na Infrastructure; a Web só recebe e mostra. A Application ganha uma interface para definir o tenant, que a Web implementa (R1) |
| III. Testes primeiro, contra dependências reais | ✅ | ✅ Cada cenário de aceitação vira teste de integração; a transação é provada com uma falha forçada no banco (trigger no teste) e a corrida com dois cadastros simultâneos |
| IV. Notificação, não exceção | ✅ | ✅ Endereço em uso, reservado ou inválido, celular inválido, senha fora da regra e falta de aceite voltam como `Notificacao`. Falha do SMTP vira uma exceção própria, que o cadastro trata sem desfazer nada (R9) |
| V. Dados com cuidado | ✅ | ✅ Datas em UTC (início e fim do teste, aceite); IDs v7; log de segurança só com ids; o seed continua sem senha |
| Restrições: limite de tentativas nas páginas públicas | ⚠️ | ✅ Limitador de 5 cadastros por hora por IP (R8). O resto das páginas públicas fica no E10-06 |

## Project Structure

### Documentation (this feature)

```text
specs/037-cadastro-publico/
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
├── SaasEstetica.Domain/
│   ├── Tenants/EnderecoDoEstabelecimento.cs   # formato, sugestão a partir do nome, palavras reservadas
│   ├── Comum/Celular.cs                       # celular brasileiro normalizado (+55DDNNNNNNNNN)
│   ├── Assinaturas/Assinatura.cs              # assinatura em teste de 14 dias
│   └── Documentos/AceiteDeDocumento.cs        # aceite de uma versão dos termos ou da política
├── SaasEstetica.Application/
│   ├── Cadastro/CadastrarEstabelecimento.cs   # caso de uso e porta ICadastroDeEstabelecimentos
│   ├── Documentos/DocumentosLegais.cs         # versões vigentes dos termos e da política
│   ├── Acesso/                                # Entrar (conta sem confirmação), ConfirmarEmail,
│   │                                          # EmailDeConfirmacao, FalhaNoEnvioDeEmailException
│   └── Tenancy/IDefinicaoDoTenant.cs
├── SaasEstetica.Infrastructure/
│   ├── Cadastro/CadastroDeEstabelecimentos.cs # transação: tenant, dona, assinatura e aceites
│   ├── Identidade/                            # Usuario (nome), provedor do token de confirmação, ContasDaEquipe
│   ├── Persistencia/Configuracoes/            # Assinatura e AceiteDeDocumento
│   └── Persistencia/Migrations/*_CadastroPublico.cs
└── SaasEstetica.Web/
    ├── Controllers/CadastroController.cs      # /cadastro e /cadastro/confirme-seu-email
    ├── Controllers/DocumentosController.cs    # /termos e /privacidade
    ├── Areas/Publico/Controllers/AcessoDaEquipeController.cs   # + /{slug}/painel/confirmar-email
    ├── Acesso/LimiteDeCadastros.cs            # limitador por IP
    └── wwwroot/js/cadastro.js                 # sugestão do endereço enquanto a dona digita
tests/
├── SaasEstetica.UnitTests/                    # Domain (endereço, celular, assinatura) e casos de uso
└── SaasEstetica.IntegrationTests/
    ├── Cadastro/                              # cenários da spec, transação, corrida, limite, reservados
    └── Isolamento/ExemplosDeIsolamento.cs     # Assinatura e AceiteDeDocumento
database/seed/demonstracao.sql                 # nome da dona e assinatura de demonstração
```

**Structure Decision**: segue a estrutura que já existe. O cadastro fica fora das áreas (como o `/entrar`),
porque ainda não há estabelecimento na URL.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| A Application ganha `IDefinicaoDoTenant`, que deixa a Infrastructure definir o tenant de um escopo | O cadastro precisa gravar a conta, a assinatura e os aceites de um tenant que acabou de ganhar Id, com o filtro, o interceptador e a RLS valendo | Gravar sem tenant exigiria abrir uma exceção na RLS para o cadastro; criar o `DbContext` à mão deixaria o `UserManager` do Identity de fora |
| Exceção própria para falha de envio de e-mail | O cadastro já foi gravado quando o e-mail sai; sem tratar a falha, a dona veria um erro e, ao tentar de novo, "endereço em uso" | Pegar qualquer exceção esconderia falhas de verdade (banco, programação) |
