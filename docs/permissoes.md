# Permissões

O que cada papel pode fazer no produto (PRD, seção 4). A fonte é o código, em `Politicas.Matriz`
(`src/SaasEstetica.Web/Autorizacao/Politicas.cs`); o teste `MatrizDePermissoesTests` falha se esta tabela e o
código ficarem diferentes.

## Papéis

| Papel | Quem é |
|---|---|
| `Dono` | A dona ou gestora do estabelecimento. Se também atende, continua Dono e ganha a coluna na agenda pelo cadastro de profissional |
| `Recepcao` | Secretária ou gerente: cuida da agenda e das clientes, sem mexer em assinatura, equipe ou serviços |
| `Profissional` | Quem atende: vê a própria agenda e o histórico das clientes que vai atender |
| `Cliente` | A cliente final, na área dela da página pública (card E10-03) |
| `Plataforma` | A nossa equipe, na área Plataforma, sem tenant (card E02-08) |

Cada conta tem um papel por estabelecimento. A mesma pessoa em dois estabelecimentos tem duas contas e pode
ter papéis diferentes em cada uma.

## Matriz

| Política | Dono | Recepção | Profissional | Cliente | Plataforma | O que libera |
|---|---|---|---|---|---|---|
| `PodeUsarOPainel` | ✅ | ✅ | ✅ | — | — | Entrar no painel do estabelecimento |
| `PodeVerTodaAgenda` | ✅ | ✅ | — | — | — | Ver a agenda de todas as profissionais |
| `PodeVerPropriaAgenda` | ✅ | ✅ | ✅ | — | — | Ver a própria agenda (para a profissional, só ela) |
| `PodeGerenciarAgendamentos` | ✅ | ✅ | — | — | — | Criar, remarcar, confirmar e cancelar agendamentos de qualquer profissional |
| `PodeConcluirAtendimento` | ✅ | ✅ | ✅ | — | — | Marcar o atendimento como em andamento, concluído ou falta |
| `PodeGerenciarClientes` | ✅ | ✅ | — | — | — | Cadastrar e editar clientes |
| `PodeVerHistoricoDaCliente` | ✅ | ✅ | ✅ | — | — | Ver o histórico de atendimentos da cliente |
| `PodeGerenciarServicos` | ✅ | — | — | — | — | Cadastrar serviços, categorias e preços |
| `PodeGerenciarEquipe` | ✅ | — | — | — | — | Convidar, ativar e desativar pessoas da equipe e profissionais |
| `PodeGerenciarEstabelecimento` | ✅ | — | — | — | — | Dados, horário de funcionamento e regras de agendamento |
| `PodeGerenciarAssinatura` | ✅ | — | — | — | — | Plano, faturas, cartão e cancelamento da assinatura |
| `PodeVerRelatorios` | ✅ | — | — | — | — | Relatórios e faturamento estimado |
| `PodeUsarAreaDaCliente` | — | — | — | ✅ | — | Meus agendamentos, na página pública |
| `PodeUsarAPlataforma` | — | — | — | — | ✅ | Área Plataforma (o acesso aos dados de um tenant ainda exige `IAcessoDaPlataforma`) |

## Política e dado

A política diz se a pessoa pode abrir a tela; quais linhas ela vê é regra da consulta. A profissional passa
em `PodeVerPropriaAgenda`, e a consulta da agenda (cards E09-03 e E09-04) mostra só os agendamentos da
profissional ligada à conta dela. O isolamento entre estabelecimentos continua por conta das três barreiras
de tenant, independente do papel.

## Como usar

- No controller ou na action: `[Authorize(Policy = Politicas.PodeGerenciarEquipe)]`. Não use
  `[Authorize(Roles = ...)]` nem `User.IsInRole` solto: a regra fica espalhada e sai da matriz.
- Política nova: acrescente em `Politicas.Matriz`, nesta tabela e, se for o caso, um teste com o papel que
  não pode passar.
