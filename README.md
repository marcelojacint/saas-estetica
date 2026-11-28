# SaaS Estética

Sistema por assinatura para clínicas de estética, studios de beleza e profissionais autônomos organizarem agenda, clientes e serviços, com agendamento online pela própria cliente.

- **Assinatura** com 1 profissional incluído e valor extra por profissional agendável
- **Multitenant** em banco único, isolado por `TenantId`: a empresa que assina é a raiz dos dados (ADR 0005)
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
| [Permissões](docs/permissoes.md) | Papéis, políticas e o que cada papel pode fazer |
| [Design](DESIGN.md) | Cores, tipografia, layouts e componentes das telas; exemplos vivos em `/guia` |

## Estrutura

```
src/      Domain · Application · Infrastructure · Web (MVC)
tests/    UnitTests · IntegrationTests · E2E (Playwright)
docs/     PRD, arquitetura, ADRs, fluxo, backlog
specs/    specs dos cards de 5 pontos ou mais (spec-kit): spec, plano e tarefas
scripts/  automações do GitHub (backlog → cards, status do quadro)
.github/  CI, CodeQL, revisão de dependências, padrão de PR, templates
```

## Rodando do zero

Pré-requisitos:

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0). O `global.json` pede a 10.0.100 ou mais nova da linha 10.0.
- Git.
- Docker, para o SQL Server e o Mailpit de desenvolvimento e, mais adiante, para os testes de integração com Testcontainers.

```bash
git clone https://github.com/marcelojacint/saas-estetica.git
cd saas-estetica
docker compose up -d --wait                             # SQL Server 2022 e Mailpit
dotnet build SaasEstetica.slnx                          # restaura os pacotes e compila
dotnet test SaasEstetica.slnx --filter "Category!=E2E"  # os mesmos testes do CI
dotnet run --project src/SaasEstetica.Web               # abre em http://localhost:5189
```

Para HTTPS, use `--launch-profile https` (https://localhost:7014) e gere o certificado de desenvolvimento com `dotnet dev-certs https --trust`.

### Serviços locais

| Serviço | Endereço | Uso |
|---|---|---|
| SQL Server 2022 (Developer) | `127.0.0.1,1433`, usuário `sa`, senha `Dev_SaasEstetica2026` | Banco `SaasEstetica`, criado pelas migrations |
| Mailpit | SMTP em `127.0.0.1:1025`, caixa de entrada em http://localhost:8025 | Guarda os e-mails que o app envia em desenvolvimento, sem entregar a ninguém |

Os endereços e a senha já estão no `appsettings.Development.json`. A senha só vale para esse container (AGENTS.md, regra 6).

`docker compose down` para os serviços e mantém os dados. `docker compose down -v` apaga também o volume do banco, para começar do zero.

### Banco e migrations

As migrations ficam em `src/SaasEstetica.Infrastructure/Persistencia/Migrations`. O `dotnet ef` é ferramenta local do repositório (`.config/dotnet-tools.json`), na mesma versão do EF Core:

```bash
dotnet tool restore    # uma vez por clone
dotnet ef database update --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web
dotnet ef migrations add NomeDaMudanca --project src/SaasEstetica.Infrastructure --startup-project src/SaasEstetica.Web --output-dir Persistencia/Migrations
```

O `database update` cria o banco `SaasEstetica` no SQL Server do compose e aplica o que faltar. Depois, para ter um estabelecimento de demonstração em http://localhost:5189/studio-demonstracao:

```bash
docker compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P Dev_SaasEstetica2026 -d SaasEstetica -b -i /dev/stdin < database/seed/demonstracao.sql
```

O seed também cria a conta `dona@demonstracao.local`, sem senha, para nenhuma credencial ficar no repositório. Na primeira vez, abra http://localhost:5189/studio-demonstracao/painel/esqueci-a-senha, informe esse e-mail e use o link que chega no Mailpit (http://localhost:8025) para criar a senha. Depois, entre por http://localhost:5189/entrar.

Para testar um estabelecimento do zero, crie a conta em http://localhost:5189/cadastro. O link de confirmação do e-mail chega no Mailpit; sem ele, o painel não abre.

 Procedures e scripts de segurança seguem as regras de [`database/README.md`](database/README.md). O CI gera o script idempotente das migrations e publica como artefato `script-migrations`.

### Regras do build

- Aviso do compilador quebra o build: `TreatWarningsAsErrors` está ligado em toda a solução. Corrija o aviso em vez de suprimir.
- `Directory.Build.props` define framework, versão da linguagem, nullable e usings para todos os projetos. Não repita essas propriedades nos `.csproj`.
- As versões dos pacotes NuGet ficam todas em `Directory.Packages.props`. No `.csproj` vai só o nome: `<PackageReference Include="Pacote" />`.
- O teste em `tests/SaasEstetica.UnitTests/Arquitetura` confere a regra de dependência entre camadas. Projeto novo em `src/` precisa entrar nesse teste.

## Workflows

| Workflow | Quando roda | O que faz |
|---|---|---|
| CI | Push na `main` e PRs | Build, testes e cobertura |
| CodeQL | Push, PRs e semanal | Análise de segurança do C# e dos workflows |
| Revisão de dependências | PRs | Bloqueia pacote com vulnerabilidade alta |
| Padrão do PR | PRs | Título em Conventional Commits e ligação com card |
| Backlog → GitHub | Manual ou mudança no backlog | Cria labels, marcos, cards e o Project |
| Automação do quadro | Issues e PRs | Move os cards entre as colunas |
