# ADR 0005 — Banco único, com a empresa como raiz dos dados

- **Status**: aceita
- **Data**: 28/11/2026
- **Substitui em parte**: [ADR 0002](0002-multitenancy-banco-unico.md) (o catálogo com `BancoDedicado` e a promoção de tenant para banco dedicado)

## Contexto
O ADR 0002 escolheu banco e esquema compartilhados, mas deixou previsto um caminho para mover um
estabelecimento grande para um banco próprio: a coluna `BancoDedicado` no catálogo, um resolver de conexão
por tenant (card #36), a ferramenta de promoção (#112) e o runner de migrations em vários bancos (#113).

O dono do produto decidiu que o produto tem **um único banco**, para gerar menos custo: a empresa que paga
é a raiz, os funcionários pertencem à empresa e os clientes também. Cada banco a mais multiplica custo de
hospedagem, backup, migrations e operação, e o público (estéticas pequenas) não justifica esse caminho agora.

## Decisão
1. **Um único banco** (`SaasEstetica`) para todos os estabelecimentos. Não há banco dedicado por tenant.
2. **A empresa é a raiz**: a tabela `Tenants` é o estabelecimento que assina. Toda entidade de dados do
   estabelecimento (`ITenantOwned`) tem chave estrangeira de `TenantId` para `Tenants.Id`, criada por
   convenção no `SaasEsteticaDbContext`, sem exclusão em cascata. Funcionários (`Usuarios`) e clientes
   (`Clientes`, card #61) apontam para a empresa; a assinatura (#45) também.
3. A coluna `BancoDedicado` sai do catálogo. Os cards #36, #112 e #113 são fechados como não planejados.
   O #114 (restaurar um único estabelecimento a partir do backup) continua: com banco único, ele é a forma
   de desfazer um erro num estabelecimento sem mexer nos outros.
4. Continuam valendo do ADR 0002: `TenantId` em toda tabela do estabelecimento, IDs `Guid` gerados na
   aplicação e as três barreiras de isolamento (filtro do EF, interceptador e RLS).

## Consequências
- Um banco só para hospedar, fazer backup e migrar. O deploy aplica as migrations uma vez.
- O banco recusa dado de empresa que não existe e a exclusão de empresa com dados; a saída de uma empresa
  passa pela política de retenção (PRD, seção 5.4), não por um `DELETE`.
- O "vizinho barulhento" (um estabelecimento que pesa para os outros) passa a ser tratado com índices que
  começam por `TenantId`, consultas paginadas e, se preciso, subindo o plano do banco. Separar
  estabelecimentos em bancos diferentes, se um dia for necessário, pede um ADR novo.
- Os IDs em `Guid` continuam úteis para exportar os dados de um estabelecimento (LGPD) e para a
  restauração por estabelecimento (#114) sem colisão.

## Alternativas consideradas
- **Manter a saída para banco dedicado** (ADR 0002): flexível para redes grandes, mas custa código, testes e
  operação antes de existir um cliente que precise.
- **Banco por estabelecimento desde o início**: isolamento máximo, custo alto demais para estéticas pequenas.
