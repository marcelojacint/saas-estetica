# ADR 0003 — SQL Server como banco de dados

- **Status**: proposta (confirmar com o time)
- **Data**: 27/11/2026

## Contexto
O padrão técnico do time é SQL Server, com uso de stored procedures nos pontos críticos. O multitenancy depende de Row-Level Security e o produto precisa de restauração pontual em produção.

## Decisão
- **SQL Server**: Azure SQL Database em homologação e produção e SQL Server 2022 em Docker no desenvolvimento.
- **EF Core 10** para escrita e consultas comuns, e **Dapper** para procedures e relatórios.
- Procedures versionadas em `database/procedures/` e aplicadas por migration (`migrationBuilder.Sql`).
- RLS com `SESSION_CONTEXT` (ver ADR 0002).

## Consequências
- Aproveita o conhecimento do time e o RLS nativo.
- O SQL Server Express (gratuito) limita cada banco a 10 GB. Em produção use Azure SQL, ou planeje a promoção de tenants antes de chegar perto do limite se hospedar em VPS.

## Alternativa
**PostgreSQL**: também tem RLS nativo e hospedagem mais barata em VPS. Se a decisão de hospedagem cair para VPS, vale reavaliar. O EF Core e o desenho multitenant mudam pouco, mas as procedures precisariam ser reescritas como funções PL/pgSQL.
