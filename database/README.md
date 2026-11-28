# Scripts de banco

| Pasta | Conteúdo |
|---|---|
| `procedures/` | Stored procedures (ex.: `sp_ReservarHorario`), aplicadas por migration com `migrationBuilder.Sql` |
| `seguranca/` | Row-Level Security: função de predicado e `SECURITY POLICY` por tabela com `TenantId` |

Regra: todo script aqui é versionado e aplicado por migration. Nada roda "na mão" em homologação ou produção.
Ver [ADR 0002](../docs/adr/0002-multitenancy-banco-unico.md) e [ADR 0003](../docs/adr/0003-banco-sql-server.md).
