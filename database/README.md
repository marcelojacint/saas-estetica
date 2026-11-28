# Scripts de banco

| Pasta | Conteúdo |
|---|---|
| `procedures/` | Stored procedures (ex.: `sp_ReservarHorario`) |
| `seguranca/` | Row-Level Security: schema `seguranca`, função de predicado (`fn_PredicadoTenant`) e o procedimento que gera a política a partir das tabelas com `TenantId` (`sp_AtualizarPoliticaTenant`) |
| `seed/` | Dados fictícios para desenvolvimento local (`demonstracao.sql`) |

Os scripts de `procedures/` e `seguranca/` são versionados e aplicados por migration. Nada roda "na mão" em homologação ou produção. A exceção é o `seed/`, que só roda na sua máquina, à mão, e nunca entra numa migration.
Ver [ADR 0002](../docs/adr/0002-multitenancy-banco-unico.md) e [ADR 0003](../docs/adr/0003-banco-sql-server.md).

## Como um script chega no banco

Os arquivos `.sql` desta pasta vão embutidos no assembly da Infrastructure. A migration lê o arquivo com `ScriptSql.Ler`:

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql(ScriptSql.Ler("procedures/sp_ReservarHorario.sql"));
}
```

`ScriptSql.Ler` põe o script dentro de `EXEC(N'...')`. Sem isso, o script idempotente que o CI gera quebraria, porque ele coloca cada comando dentro de um `IF ... BEGIN ... END`, e `CREATE PROCEDURE`, `FUNCTION`, `SCHEMA` e `SECURITY POLICY` precisam estar sozinhos no lote.

## Tabela de estabelecimento nova

A migration que cria uma tabela com `TenantId` termina chamando o procedimento que refaz a política de RLS:

```csharp
migrationBuilder.Sql("EXEC seguranca.sp_AtualizarPoliticaTenant;");
```

O teste `Migrations_deixam_toda_tabela_com_TenantId_na_politica` falha se faltar. SQL manual e Dapper usam a conexão do `DbContext` (`Database.GetDbConnection()`), que já abre com o tenant na sessão; numa conexão aberta por fora, a RLS não mostra nenhuma linha.

A função `fn_PredicadoTenant` não pode ser alterada enquanto a política existir. Uma versão nova dela vem num `.v2`, numa migration que faz `DROP SECURITY POLICY seguranca.PoliticaTenant` antes e chama o `sp_AtualizarPoliticaTenant` depois.

## Coluna nova em tabela que já tem dados

Um `UPDATE` dentro da migration não enxerga as linhas das tabelas com `TenantId`: a migration roda sem tenant na sessão e a RLS esconde tudo. Para preencher uma coluna nova, use o `defaultValue` da própria criação (o SQL Server preenche as linhas existentes sem passar pela RLS) e, se o valor padrão não fizer sentido depois, tire o `DEFAULT` em seguida, como na migration `Papeis`.

## Regras dos arquivos

- Um objeto por arquivo, com o nome do objeto: `procedures/sp_ReservarHorario.sql`.
- Sem `GO`. O arquivo inteiro é um lote só.
- Procedures e funções usam `CREATE OR ALTER`.
- Arquivo que já entrou na `main` não muda mais. Para alterar o objeto, copie para `sp_ReservarHorario.v2.sql`, edite a cópia e crie uma migration nova que leia o v2. Assim cada migration aplica sempre a mesma versão do objeto, inclusive num banco criado do zero, quando a v1 roda antes das tabelas e colunas que a v2 usa.

O teste `Script_idempotente_roda_duas_vezes_no_mesmo_banco` (em `tests/SaasEstetica.IntegrationTests/Persistencia`) aplica o script do CI duas vezes num banco vazio e falha se algum arquivo quebrar essas regras.
