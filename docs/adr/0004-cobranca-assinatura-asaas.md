# ADR 0004 — Cobrança da assinatura pelo Asaas, com extra por profissional

- **Status**: proposta (confirmar com o time)
- **Data**: 27/11/2026

## Contexto
O estabelecimento paga uma mensalidade com 1 profissional incluído e um valor por profissional agendável adicional. O público é brasileiro e pequeno: precisa de Pix, boleto e cartão, de preferência com cobrança recorrente automática.

## Decisão
- Gateway **Asaas**, usando **Assinaturas**: o Asaas gera as cobranças de cada ciclo, e a integração acompanha o status pelos webhooks. Isso cobre cartão, boleto e Pix, e assinaturas criadas pela API podem oferecer o Pix Automático ao pagador.
- O valor da assinatura é recalculado quando muda o número de profissionais agendáveis. O aumento gera uma cobrança avulsa proporcional e atualiza o valor dos próximos ciclos; a redução vale a partir do próximo ciclo.
- Webhooks idempotentes: o evento bruto é gravado com chave única antes de processar.
- Tudo atrás de `IGatewayPagamento`, para poder trocar de gateway (Mercado Pago, Stripe, Pagar.me) sem mexer nas regras.

## Consequências
- Menos código de recorrência do nosso lado.
- Dependência de um fornecedor. Mitigada pela interface e por guardar o histórico das faturas no nosso banco.
- Precisamos de conta de homologação (sandbox) do Asaas para os testes de integração.
