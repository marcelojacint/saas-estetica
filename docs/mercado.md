# Referência de mercado

Levantamento feito em 27/11/2026 para embasar o [PRD](PRD.md). Preços mudam com frequência: confira nas fontes antes de usar em material comercial.

## 1. Concorrentes e preço

| Produto | Origem | Modelo de cobrança | Preço publicado | Observações |
|---|---|---|---|---|
| **Trinks** | BR | Faixa de profissionais | Mensal: R$ 110 (1–2), R$ 158 (3–4), R$ 291 (5–10), R$ 406 (11–20), R$ 621 (21–30). Anual: a partir de R$ 76/mês (1–2) | Mais de 16 mil estabelecimentos. Agenda online, site/app para agendar, estoque, comissões, pacotes e fidelidade. Lembrete e mensagens por WhatsApp são add-on pago |
| **Avec** | BR | Sob consulta | — | Maior base do setor no Brasil (mais de 40 mil espaços em 2021). App da cliente com assinatura de descontos (Avec+) e app do profissional |
| **Belle Software** | BR | Sob consulta | — | Voltado a clínicas de estética de médio e grande porte |
| **Linx Estética** | BR | Sob consulta | — | Franquias com política comercial por rede, pacotes de serviços e financeiro |
| **Booksy** | Global | Base + por profissional | US$ 29,99/mês + US$ 20 por profissional adicional | Todas as funcionalidades no plano: pacotes, memberships, vale-presente, gestão de recursos e lista de espera automática |
| **Fresha** | Global | Por profissional agendável | US$ 19,95/mês (1 profissional) ou US$ 14,95 por profissional agendável no plano Team | Deixou o modelo gratuito em 2025. Cobra por "bookable team member", com franquia de SMS/WhatsApp e e-mails por profissional |
| Planos menores BR (Agende-me, Tua Agenda, BarbeiroApp, AppBeleza…) | BR | Plano fixo ou freemium | A partir de R$ 19,90/mês | Foco em autônomos e studios pequenos |

**Leitura para o nosso produto**
- Cobrar **por profissional agendável** já é o padrão global (Booksy e Fresha). No Brasil, o líder cobra por **faixas**, o que pesa para quem está entre uma faixa e outra (ex.: 5 profissionais pagam o mesmo que 10).
- Há um vão de preço entre os apps de R$ 20–40 (pouca gestão) e o líder (R$ 110 ou mais). A hipótese do PRD (R$ 59,90 + R$ 19,90 por profissional) mira esse vão.
- WhatsApp é o principal motivo de reclamação de custo escondido. Deixar claro o que está incluído é um diferencial de venda.
- Planos de estética do mercado já deixam explícito que **recepção e administradores não contam como profissionais**. Adotamos a mesma regra.

## 2. Funcionalidades que o mercado considera básicas

| Funcionalidade | Trinks | Booksy | Fresha | Nosso MVP | Nossa Fase 2+ |
|---|---|---|---|---|---|
| Agenda por profissional | ✅ | ✅ | ✅ | ✅ | |
| Agendamento online 24h pela cliente | ✅ | ✅ | ✅ | ✅ | |
| Página/link próprio do estabelecimento | ✅ | ✅ | ✅ | ✅ | |
| Lembrete automático | ✅ (WhatsApp pago à parte) | ✅ | ✅ | ✅ e-mail | WhatsApp |
| Cadastro e histórico de clientes | ✅ | ✅ | ✅ | ✅ | |
| Pacotes de sessões | ✅ | ✅ | ✅ | | ✅ |
| Comissões | ✅ | ✅ | ✅ | | ✅ |
| Estoque | ✅ | ✅ | ✅ | | ✅ |
| Fidelidade / vale-presente | ✅ | ✅ | ✅ (add-on) | | ✅ |
| Lista de espera | | ✅ | | | ✅ |
| Salas e equipamentos (recursos) | | ✅ | | | ✅ |
| Anamnese digital, termo e fotos antes/depois | Específico de clínicas | | | | ✅ |
| Sinal / pré-pagamento | | ✅ | ✅ | | ✅ Pix |

Para clínicas de estética, o diferencial em relação a salões é a parte clínica leve: **ficha de anamnese digital, termo de consentimento com assinatura, fotos antes e depois e acompanhamento pós-procedimento**. Sistemas de nicho (Baseportal, iterclinic) vendem exatamente isso.

## 3. Faltas (no-show)

- Fornecedores de software para o setor relatam faltas de 15–20% em salões sem lembrete automático e quedas de 30% a mais de 50% com confirmação automática em duas vias. São dados de fornecedores e servem como ordem de grandeza, não como promessa.
- A sequência mais citada é confirmação imediata, lembrete 24 h antes com opção de confirmar ou remarcar e, em serviços caros, sinal antecipado por Pix.
- Cobrar um sinal simbólico em consultas gratuitas ou de avaliação reduz muito a falta nesse tipo de horário.

Por isso o MVP já nasce com confirmação e lembrete por e-mail, status `Faltou` medido desde o primeiro dia e, na Fase 2, WhatsApp e sinal por Pix.

## 4. Cobrança recorrente no Brasil (Asaas)

- **Assinaturas**: o Asaas gera as cobranças de cada ciclo sozinho, por cartão, boleto ou Pix. A integração acompanha o status pelos webhooks.
- **Pix Automático**: débito recorrente via Pix depois de uma autorização do pagador, com experiência parecida com débito automático. Assinaturas criadas pela API já podem oferecer o Pix Automático ao pagador sem uma segunda integração.
- Uma assinatura com `billingType = PIX` **não** é Pix Automático: nela a cliente paga cada cobrança.
- O Asaas documenta idempotência no recebimento de webhooks. Nosso endpoint precisa tratar o mesmo evento chegando mais de uma vez.

## 5. LGPD no contexto de estética

- Dado de saúde é **dado pessoal sensível** (art. 5º, II, e art. 11 da LGPD). Ficha de anamnese, contraindicações e fotos de procedimentos entram nessa categoria.
- Em estética e dermatologia, fotos corporais podem expor cicatrizes, procedimentos íntimos e autoestima. Exigem cuidado extra no acesso e no compartilhamento.
- Não é preciso consentimento para tudo: cada operação precisa de uma **base legal** (execução de contrato para o agendamento, tutela da saúde ou consentimento específico para dados clínicos, consentimento para marketing e uso de imagem).
- Papéis: o estabelecimento é o **controlador** dos dados das clientes dele; o SaaS é o **operador**. Isso vai para os termos de uso e o contrato de tratamento de dados.

*Isto é um resumo de referência, não parecer jurídico. Validar com advogado antes do piloto pago.*

## 6. Arquitetura multitenant — referências

- A Microsoft descreve os modelos de tenancy para SaaS: banco por tenant, banco multitenant com coluna identificadora de tenant e modelos híbridos. Também alerta que trocar de modelo depois costuma sair caro. Por isso decidimos já no início como **promover** um tenant para banco próprio (híbrido).
- No modelo compartilhado, o isolamento depende do código da aplicação e do `TenantId` em cada linha. Por isso adotamos as três barreiras descritas no [ADR 0002](adr/0002-multitenancy-banco-unico.md).

## Fontes

- Trinks — planos e preços: https://sistema.trinks.com/fale-conosco-comercial-whytrinks · https://negocios.trinks.com/planos/
- Trinks — base de estabelecimentos (App Store): https://apps.apple.com/ng/app/trinks-com/id628518776
- Comparativo com WhatsApp como add-on no Trinks: https://genda.work/melhor-sistema-para-barbearia
- Avec — base de espaços: https://monitormercantil.com.br/demanda-do-mercado-de-beleza-aumenta-73-em-um-ano/
- Booksy — preços: https://biz.booksy.com/en-us/pricing · funcionalidades: https://biz.booksy.com/en-us/pricing-plans
- Fresha — preços: https://fresha.com/pricing · análise 2026: https://recurdash.com/subscription-pricing/fresha
- Plano de estética com regra "recepção e administradores não contam": https://www.asaas.com/c/1ohxmgn91kvg0qaw
- Belle Software e Clinicorp para estética: https://ggcontabilidade.com/?p=17748
- Linx Estética: https://www.b2bstack.com.br/product/linx-estetica
- Baseportal — anamnese digital e termo com assinatura: https://www.baseportal.io/solucoes/estetica
- Faltas e lembretes: https://resources.rework.com/pt/libraries/beauty-center-growth/automated-appointment-reminders · https://simplybook.me/br/blog/cost-of-no-shows
- Asaas — assinaturas: https://docs.asaas.com/docs/assinaturas-recorrência · Pix Automático: https://docs.asaas.com/docs/pix-automatico · diferenças: https://docs.asaas.com/docs/diferen%C3%A7a-entre-pix-autom%C3%A1tico-e-assinaturas-1 · oferta automática: https://docs.asaas.com/docs/oferta-automática-de-pix-automático-em-assinaturas-via-api
- LGPD e estética: https://www.migalhas.com.br/depeso/455094/quando-a-intimidade-do-paciente-se-torna-risco-para-as-clinicas · https://www.migalhas.com.br/depeso/456531/lgpd-na-saude-prontuario-sigilo-e-direitos-do-paciente
- Microsoft — modelos de tenancy: https://learn.microsoft.com/en-us/azure/sql-database/saas-tenancy-app-design-patterns · https://learn.microsoft.com/en-ca/azure/architecture/guide/multitenant/considerations/tenancy-models
