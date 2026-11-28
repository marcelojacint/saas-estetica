# ADR 0002 — Multitenancy em banco único com promoção para banco dedicado

- **Status**: aceita, substituída em parte pela [ADR 0005](0005-banco-unico-sem-banco-dedicado.md): não há banco dedicado nem a coluna `BancoDedicado`; o resto continua valendo
- **Data**: 27/11/2026

## Contexto
O produto atende muitos estabelecimentos pequenos. Ter um banco por estética multiplicaria custo, migrations e backups. Ao mesmo tempo, alguns clientes podem crescer muito (rede de clínicas) ou exigir isolamento por contrato. A Microsoft alerta que trocar o modelo de tenancy depois costuma sair caro, então o caminho de saída precisa estar previsto desde já.

## Decisão
1. **Banco e esquema compartilhados**, com coluna `TenantId` em toda tabela de dados de estabelecimento.
2. **Catálogo de tenants** com o campo `BancoDedicado`. Vazio significa banco compartilhado; preenchido, aponta para o segredo da connection string do banco próprio. A conexão é resolvida por requisição (`ITenantConnectionResolver`).
3. **IDs `Guid` gerados pela aplicação**, para que os dados de um tenant possam ser copiados para outro banco sem colisão.
4. **Três barreiras de isolamento**: filtro global do EF Core, interceptador de gravação e Row-Level Security no SQL Server com `SESSION_CONTEXT`.
5. Testes de isolamento automatizados rodando em todo PR.

## Consequências
- Custo baixo e um só esquema para evoluir.
- O risco de "vizinho barulhento" fica mitigado pela promoção para banco dedicado.
- Toda consulta e índice precisa considerar o `TenantId` (regra no `AGENTS.md` e na revisão de PR).
- Restaurar um único tenant a partir de backup exige script de cópia filtrada. Fica documentado como runbook na Fase 3.

## Alternativas consideradas
- **Banco por tenant desde o início**: isolamento máximo, mas caro e trabalhoso para centenas de estéticas pequenas.
- **Schema por tenant**: complica migrations e não combina bem com o EF Core.
