# PRD — SaaS de agendamento e gestão para estéticas

| | |
|---|---|
| **Status** | Rascunho v0.1 — em validação |
| **Dono do produto** | Marcelo |
| **Atualizado em** | 27/11/2026 |
| **Stack** | ASP.NET Core MVC (.NET 10), Clean Architecture, SQL Server |
| **Documentos relacionados** | [Referência de mercado](mercado.md) · [Arquitetura](arquitetura.md) · [ADRs](adr/) · [Fluxo de trabalho dos cards](fluxo-de-trabalho.md) · [Skills e agentes de IA](ia/skills-e-agentes.md) · [Backlog](backlog/backlog.yml) |

---

## 1. Resumo

Um sistema por assinatura para clínicas de estética, studios de beleza, esmalterias e profissionais autônomos organizarem a agenda, os clientes e os serviços. A cliente final entra numa página do estabelecimento, cria a conta dela e agenda sozinha, a qualquer hora.

O estabelecimento paga uma mensalidade que já inclui um profissional. Cada profissional a mais que atende pela agenda soma um valor extra à mensalidade.

Todos os estabelecimentos ficam num único banco de dados, separados por um identificador de tenant (`TenantId`). Quando um cliente crescer muito ou exigir isolamento, os dados dele podem ser movidos para um banco próprio sem mudar o código.

## 2. Problema

- Grande parte das estéticas pequenas ainda marca horário pelo WhatsApp e num caderno ou planilha. A dona responde mensagem o dia todo, inclusive fora do expediente, e perde agendamento quando demora a responder.
- Faltas (no-show) custam caro. Um horário vazio de um procedimento de R$ 150 não volta. Sem lembrete automático, o esquecimento é a principal causa.
- O histórico da cliente fica espalhado: o que ela já fez, quando foi a última sessão, quais sessões do pacote ainda restam.
- Os sistemas maiores do mercado cobram por faixa de profissionais. A faixa de entrada já passa de R$ 100 por mês, e o lembrete por WhatsApp costuma ser pago à parte (ver [mercado](mercado.md)).

## 3. Objetivos e não objetivos

### Objetivos (MVP)
1. Permitir que um estabelecimento se cadastre, assine e comece a usar sozinho em menos de 15 minutos.
2. Centralizar agenda, clientes, profissionais e serviços num só lugar.
3. Deixar a cliente final agendar, remarcar e cancelar sozinha, dentro das regras do estabelecimento.
4. Cobrar a assinatura de forma recorrente, com valor que acompanha o número de profissionais agendáveis.
5. Garantir que nenhum estabelecimento veja dados de outro, nem por erro de código.

### Não objetivos (por enquanto)
- Marketplace para a cliente final descobrir estabelecimentos.
- Emissão de nota fiscal de serviço do estabelecimento.
- Prontuário médico. Procedimentos médicos ficam de fora; anamnese estética entra na Fase 2.
- App nativo. O MVP é web responsivo; um PWA pode vir na Fase 3.

## 4. Público e personas

| Persona | Quem é | O que precisa |
|---|---|---|
| **Dona / Gestora** (papel `Dono`) | Esteticista dona do espaço, às vezes atende também | Ver a agenda de todos, cadastrar serviços e equipe, acompanhar faturamento, controlar a assinatura |
| **Recepção** (papel `Recepcao`) | Secretária ou gerente | Marcar, remarcar e confirmar horários; cadastrar clientes; não mexe em assinatura |
| **Profissional** (papel `Profissional`) | Funcionária ou parceira que atende | Ver a própria agenda, marcar atendimento como concluído, ver o histórico da cliente que vai atender |
| **Cliente final** (papel `Cliente`) | Quem consome o serviço | Agendar pelo celular em poucos toques, receber lembrete, remarcar sem precisar ligar |
| **Admin da plataforma** (papel `Plataforma`) | Nossa equipe | Ver tenants, planos, inadimplência, suporte; nunca acessa dados de clientes finais sem registro de auditoria |

Mercado inicial: estéticas de João Pessoa (PB), começando pela lista de prospecção da startup. O sistema é pensado para o Brasil desde o início: pt-BR, R$, Pix e fuso America/Sao_Paulo.

## 5. Modelo de negócio

### 5.1 Assinatura
- **Plano base** com 1 profissional agendável incluído.
- **Profissional adicional**: valor fixo por profissional agendável ativo além do incluído.
- **Profissional agendável** = alguém que tem coluna na agenda e pode receber agendamentos. Recepção e administradores não contam. Essa regra também aparece em planos do mercado e evita cobrar por quem só opera o sistema.
- Ciclos mensal e anual (anual com desconto equivalente a 2 meses).
- **Teste grátis** de 14 dias sem cartão, com todos os recursos e até 3 profissionais.

### 5.2 Hipótese de preço (validar com as clínicas da prospecção)

| Item | Mensal | Anual (por mês) |
|---|---|---|
| Plano base (1 profissional) | R$ 59,90 | R$ 49,90 |
| Profissional adicional | R$ 19,90 | R$ 16,90 |

Comparação: com 4 profissionais ficaria R$ 119,60/mês, contra R$ 158/mês na faixa equivalente do líder nacional. Com 8 profissionais, R$ 199,20 contra R$ 291. O preço fica em `Planos` no banco, editável pela plataforma, e não fixo no código.

### 5.3 Regras de cobrança do profissional extra
1. Ao ativar um profissional que ultrapassa o incluído, o sistema mostra antes de salvar: "Isso adiciona R$ 19,90/mês à sua assinatura. Hoje será cobrado R$ X proporcional aos dias restantes do ciclo."
2. A diferença proporcional (pró-rata por dias) é gerada como cobrança avulsa. O valor da assinatura no gateway é atualizado para os próximos ciclos.
3. Desativar um profissional reduz o valor a partir do próximo ciclo, sem reembolso do ciclo atual.
4. Durante o teste grátis não há cobrança extra, mas o limite de 3 profissionais vale.

### 5.4 Inadimplência

| Situação | Efeito |
|---|---|
| Cobrança vencida (D+0) | Aviso no painel e por e-mail para a dona |
| D+7 sem pagamento | **Modo restrito**: painel só leitura e agendamento online pausado com mensagem neutra para a cliente final |
| D+30 sem pagamento | **Suspenso**: acesso bloqueado; dados preservados |
| 90 dias suspenso | Dados anonimizados ou excluídos, após aviso, conforme política de retenção |

Pagamento confirmado (via webhook) reativa o tenant na hora.

### 5.5 Gateway
Recomendação: **Asaas**, porque cobre assinatura recorrente por cartão, boleto e Pix, Pix Automático e webhooks de eventos. Decisão registrada em [ADR 0004](adr/0004-cobranca-assinatura-asaas.md). O código fica atrás de uma interface (`IGatewayPagamento`) para permitir trocar por outro gateway.

## 6. Escopo funcional

Prioridade: **P0** = sem isso não lança · **P1** = necessário no MVP, pode vir logo depois do piloto · **P2** = Fase 2 · **P3** = Fase 3.

### 6.1 Plataforma e tenants (P0)
- Cadastro público do estabelecimento: nome, slug (`/studio-bella`), dados da dona, aceite dos termos e da política de privacidade.
- Criação automática do tenant, do usuário dono e da assinatura em teste.
- Painel da plataforma: lista de tenants, status (teste, ativo, restrito, suspenso, cancelado), plano e número de profissionais.
- Catálogo de tenants com o campo de banco dedicado (ver 9.2).

### 6.2 Identidade e acesso (P0)
- Login por e-mail e senha (ASP.NET Core Identity), recuperação de senha e confirmação de e-mail.
- Papéis: `Plataforma`, `Dono`, `Recepcao`, `Profissional`, `Cliente`.
- Usuários da equipe e clientes pertencem a um tenant. O mesmo e-mail pode existir em tenants diferentes.
- Convite de membro da equipe por e-mail.
- Bloqueio após tentativas erradas; 2FA opcional para a equipe (P1).

### 6.3 Assinatura e cobrança (P0)
- Escolha de plano e ciclo; checkout com cartão, boleto ou Pix.
- Webhook do gateway atualiza o status do tenant, de forma idempotente.
- Tela "Minha assinatura": plano, profissionais cobrados, próxima cobrança, faturas, trocar cartão e cancelar.
- Cobrança do profissional extra conforme 5.3.

### 6.4 Estabelecimento (P0)
- Dados do estabelecimento: nome, logo, endereço, telefone/WhatsApp, Instagram, fuso.
- Horário de funcionamento por dia da semana; feriados e dias fechados.
- **Regras de agendamento**: intervalo da grade (padrão 15 min), antecedência mínima (padrão 2 h), janela máxima (padrão 60 dias), prazo para a cliente cancelar ou remarcar (padrão 24 h) e se o agendamento online entra confirmado ou pendente de aprovação.

### 6.5 Profissionais (P0)
- Cadastro: nome, foto, especialidades, cor na agenda e se é agendável.
- Jornada por dia da semana, com intervalo de almoço.
- Ausências e bloqueios (férias, curso, consulta médica).
- Serviços que cada profissional executa, com duração e preço próprios opcionais.
- Vínculo opcional com um usuário de login (papel `Profissional`).

### 6.6 Serviços (P0)
- Categorias (facial, corporal, depilação, sobrancelhas e cílios, unhas, massagem…).
- Serviço: nome, descrição, duração, preço, intervalo de preparo após o atendimento, se aparece no agendamento online e orientações pré-atendimento ("venha sem maquiagem").
- **Retorno sugerido** (P1): o serviço pode sugerir retorno em X dias (ex.: retoque de micropigmentação em 30 dias).

### 6.7 Clientes (P0)
- Cadastro: nome, celular (obrigatório), e-mail, data de nascimento e observações.
- Busca rápida por nome ou telefone.
- Histórico de agendamentos e atendimentos, faltas e cancelamentos.
- Consentimentos LGPD registrados com data e versão do termo (comunicação de marketing separada).
- Mesclar cadastros duplicados (P1).
- Importar clientes por planilha CSV (P1), para facilitar a migração do caderno ou de outro sistema.

### 6.8 Agenda interna (P0)
- Visões dia (colunas por profissional) e semana (por profissional).
- Criar agendamento: cliente (existente ou cadastro rápido), serviço, profissional e horário. O sistema só oferece horários livres.
- Arrastar para remarcar (P1). No MVP, remarcar por formulário.
- Status: `Pendente` → `Confirmado` → `EmAtendimento` → `Concluido`; ou `Cancelado` (com motivo e quem cancelou) e `Faltou`.
- Encaixe manual pela equipe (permite sobrepor com confirmação explícita).
- Bloqueio de horário direto na agenda.
- **Nunca** permitir dois agendamentos sobrepostos para o mesmo profissional por concorrência (dois cliques ao mesmo tempo). Ver 9.4.

### 6.9 Agendamento online e portal da cliente (P0)
- Página pública do estabelecimento em `/{slug}`: logo, endereço, serviços com preço e duração e botão "Agendar".
- Fluxo em até 4 passos: serviço → profissional (ou "qualquer disponível") → dia e horário → identificação (login, cadastro rápido ou conta Google, P1) → confirmação.
- Área "Meus agendamentos": próximos e anteriores, remarcar e cancelar dentro do prazo, adicionar ao calendário (.ics).
- Proteção contra abuso: limite de requisições por IP e CAPTCHA invisível no cadastro (P1).
- A página respeita a identidade do estabelecimento (logo e cor principal).

### 6.10 Notificações (P0 e-mail · P2 WhatsApp)
- E-mail transacional: confirmação de agendamento, lembrete 24 h antes, cancelamento, remarcação, convite da equipe e avisos de cobrança.
- Envio assíncrono por fila (*outbox*), com nova tentativa em caso de falha.
- **WhatsApp (P2)**: lembrete com botões "Confirmar" e "Remarcar" pela API oficial; franquia mensal de mensagens por plano, com pacote extra.
- Preferências de notificação por cliente.

### 6.11 Relatórios e painel (P1)
- Início do painel: agendamentos de hoje, taxa de ocupação da semana, faltas no mês e próximos aniversariantes.
- Relatórios: atendimentos por serviço e por profissional, faturamento estimado (soma dos serviços concluídos), clientes novos × recorrentes e taxa de faltas.
- Exportação CSV.

### 6.12 LGPD, segurança e auditoria (P0)
- Política de privacidade e termos de uso versionados, com aceite registrado.
- Papéis LGPD: o estabelecimento é **controlador** dos dados das clientes dele; a plataforma é **operadora** desses dados e controladora dos dados dos assinantes. Isso precisa estar nos termos.
- Direitos do titular: a cliente pode baixar os próprios dados e pedir exclusão. A exclusão anonimiza o cadastro e mantém o histórico financeiro agregado.
- Trilha de auditoria: quem criou, alterou ou excluiu agendamento, cliente, serviço e configuração; todo acesso da plataforma a um tenant.
- Logs sem dados pessoais em texto aberto.

### 6.13 Fase 2 — retenção e receita (P2)
- **Pacotes de sessões**: vender "10 sessões de drenagem", controlar saldo, validade e consumo a cada atendimento.
- **Anamnese digital**: modelos de ficha por tipo de serviço, preenchimento pela cliente antes do atendimento, termo de consentimento com aceite e **fotos antes e depois**. São dados de saúde e de imagem, ou seja, sensíveis: criptografia, acesso só para profissional e dona e consentimento específico.
- **Sinal ou pré-pagamento por Pix** no agendamento online, configurável por serviço (reduz faltas).
- **Lista de espera**: avisa quem está na fila quando abre um horário.
- **Recursos** (salas e equipamentos, como a máquina de laser): o agendamento ocupa profissional e recurso ao mesmo tempo.
- Lembretes por WhatsApp (6.10).

### 6.14 Fase 3 — escala (P3)
- Caixa e financeiro do estabelecimento (entradas, formas de pagamento, fechamento do dia).
- Comissões por profissional e por serviço.
- Estoque de produtos usados nos procedimentos.
- Programa de fidelidade e vale-presente.
- Multiunidade (rede ou franquia).
- **Promoção de tenant para banco dedicado**, com ferramenta operacional (9.2).
- PWA instalável para a equipe.

## 7. Jornadas principais

**J1 — Onboarding do estabelecimento**
Cadastro → confirmação do e-mail → assistente em 4 passos (dados do espaço, horário de funcionamento, primeiros serviços com sugestões prontas por categoria, equipe) → link público pronto para colocar na bio do Instagram.
*Ativação* = pelo menos 1 serviço, 1 profissional com jornada e 1 agendamento criado nos primeiros 7 dias.

**J2 — Cliente agenda sozinha**
Abre o link da bio → escolhe "Limpeza de pele" → "qualquer profissional" → amanhã às 14h → cadastro rápido com nome e celular → recebe a confirmação por e-mail → 24 h antes recebe o lembrete → comparece → a profissional marca como concluído.

**J3 — Dona adiciona uma funcionária**
Equipe → Nova profissional → marca como agendável → o sistema mostra o impacto na mensalidade e o valor proporcional → confirma → a profissional recebe o convite e define a senha → já aparece como coluna na agenda.

**J4 — Inadimplência e reativação**
Cartão recusado → aviso → D+7 entra em modo restrito → a dona paga o boleto ou Pix → webhook confirma → o tenant volta a ficar ativo automaticamente.

## 8. Requisitos não funcionais

| Tema | Requisito |
|---|---|
| Isolamento | Nenhuma consulta retorna dados de outro tenant. Testes automatizados de isolamento rodam em todo PR. |
| Desempenho | p95 abaixo de 500 ms nas telas de agenda e no fluxo de agendamento online com 200 tenants ativos |
| Disponibilidade | 99,5% mensal no MVP |
| Backup | Backup diário com restauração pontual; restauração de um único tenant documentada e testada |
| Segurança | OWASP Top 10, HTTPS obrigatório, cookies `Secure`/`HttpOnly`/`SameSite`, antiforgery em todos os formulários, segredos fora do código |
| Privacidade | LGPD; dados sensíveis (Fase 2) criptografados em repouso |
| Responsividade | Agendamento online e agenda da profissional pensados primeiro para celular |
| Acessibilidade | WCAG 2.1 AA nas telas públicas |
| Localização | pt-BR, moeda BRL, datas guardadas em UTC e exibidas no fuso do tenant |
| Observabilidade | Logs estruturados com `TenantId` e `CorrelationId`, health check e alertas de erro |
| Qualidade | Cobertura mínima de 70% em Domain e Application; testes E2E (Playwright) dos fluxos J1–J3 |

## 9. Decisões técnicas principais

Detalhes em [arquitetura.md](arquitetura.md) e nos [ADRs](adr/).

### 9.1 Stack
ASP.NET Core MVC em .NET 10, Clean Architecture (Domain, Application, Infrastructure, Web), Notification Pattern para validações de negócio, EF Core para escrita e consultas comuns, Dapper com stored procedures nos pontos críticos (reserva de horário e relatórios) e SQL Server.

### 9.2 Multitenancy em banco único com saída para banco dedicado
- Toda tabela de dados do estabelecimento tem `TenantId`. Tabelas globais (planos, catálogo de tenants) não têm.
- **Três barreiras de isolamento**:
  1. filtro global do EF Core por `TenantId`;
  2. interceptador que preenche o `TenantId` no insert e bloqueia alteração ou gravação em outro tenant;
  3. **Row-Level Security do SQL Server** com `SESSION_CONTEXT('TenantId')`, que protege inclusive procedures e Dapper.
- IDs são `Guid` gerados pela aplicação, únicos no mundo todo. Assim os dados de um tenant podem ser copiados para outro banco sem colisão nem renumeração.
- O **catálogo de tenants** guarda, para cada tenant, qual banco usar. Vazio significa banco compartilhado. Preenchido, o sistema monta a conexão daquele tenant para o banco dedicado. A promoção é uma operação planejada: congelar escrita, copiar, validar, apontar e limpar.
- Critérios para promover: volume de dados muito acima da média, consumo que prejudica os outros tenants ou contrato que exija isolamento.

### 9.3 Resolução do tenant
- Painel da equipe: o tenant vem da *claim* do usuário logado.
- Página pública e portal da cliente: o tenant vem do slug na URL (`/{slug}`). Subdomínio (`slug.dominio.com.br`) fica para a Fase 3.
- A área da plataforma não tem tenant e só acessa dados de um tenant de forma explícita e auditada.

### 9.4 Concorrência na agenda
A reserva de horário passa por uma stored procedure transacional que trava a agenda do profissional no intervalo (`UPDLOCK, HOLDLOCK`) e só insere se não houver sobreposição. Retorna um código de resultado, que vira notificação na camada Application.

## 10. Métricas de sucesso

| Métrica | Meta no piloto (90 dias) |
|---|---|
| Estabelecimentos pagantes | 15 |
| Conversão de teste para pago | ≥ 30% |
| Agendamentos feitos online pela cliente | ≥ 40% do total |
| Taxa de faltas dos tenants ativos | Queda de pelo menos 30% em relação ao relato inicial |
| Churn mensal | ≤ 5% |
| Tempo médio de onboarding | ≤ 15 min |

## 11. Fases e marcos

| Marco | Conteúdo | Saída |
|---|---|---|
| **M0 — Fundação** | Solução .NET, CI, banco, multitenancy, identidade, layout base | App vazio com login e isolamento testado |
| **M1 — MVP Operação** | Estabelecimento, profissionais, serviços, clientes, agenda interna | Uma estética consegue trabalhar só com a agenda interna |
| **M2 — MVP Online e Cobrança** | Página pública, portal da cliente, e-mails, assinatura e extra por profissional, LGPD, painel da plataforma | **Lançamento do piloto pago** |
| **M3 — Fase 2 Retenção** | WhatsApp, sinal Pix, pacotes, anamnese e fotos, lista de espera, recursos | Diferencial competitivo |
| **M4 — Fase 3 Escala** | Financeiro, comissões, estoque, fidelidade, multiunidade, banco dedicado | Atender redes maiores |

O backlog completo, com critérios de aceite, está em [`docs/backlog/backlog.yml`](backlog/backlog.yml) e vira cards no GitHub Projects (ver [fluxo de trabalho](fluxo-de-trabalho.md)).

## 12. Riscos

| Risco | Impacto | Mitigação |
|---|---|---|
| Vazamento entre tenants | Crítico | Três barreiras (9.2), testes de isolamento obrigatórios no CI e revisão de segurança nos PRs que mexem em consultas |
| Concorrência gerando overbooking | Alto | Procedure transacional com trava (9.4) e teste de concorrência |
| Baixa adesão da cliente final ao agendamento online | Alto | Fluxo curto sem senha (cadastro rápido), link na bio e lembretes |
| Preço errado | Médio | Validar com as clínicas da prospecção antes de M2 e manter preço configurável |
| Custo de WhatsApp | Médio | Franquia por plano e pacote extra; e-mail como canal padrão |
| Dados sensíveis (anamnese e fotos) | Alto | Fase 2 com criptografia, consentimento específico e orientação jurídica antes de lançar |
| Equipe pequena | Médio | Escopo P0 enxuto, agentes de IA com spec-driven development e CI rigoroso |

## 13. Perguntas em aberto

1. Nome do produto e domínio.
2. Preço final (5.2), a validar com as clínicas.
3. Hospedagem: Azure (App Service + Azure SQL) ou VPS com Docker. A recomendação inicial é Azure, pela restauração pontual do banco e por ser a nuvem que o time já estuda.
4. Conta da cliente final por estabelecimento (MVP) ou conta única para vários estabelecimentos (futuro)?
5. Provedor de WhatsApp: API oficial direto da Meta ou um parceiro (BSP)?
6. Revisão jurídica dos termos de uso, da política de privacidade e do contrato de operador LGPD antes do piloto pago.
