# 12 — AUDITORIA ESPECIALIZADA: SAAS, ASAAS, BILLING & TRUSTRELEASE

---

## 1. INTEGRIDADE DO MOTOR DE FATURAMENTO (BILLING ENGINE)
- **Cálculo de Desconto de Redes:** Descontos progressivos de rede aplicam-se de forma determinística por ordem de adesão de filiais.
- **Faturas com 100% de Desconto (Bonificação):** Não disparam requisições externas para o gateway Asaas, emitindo faturas com valor R$ 0,00 internas no ledger para auditoria contábil.

---

## 2. INTEGRAÇÃO ASAAS SANDBOX
- **Criação de Clientes:** Vinculação automática do CNPJ/CPF do assinante com validação de formato.
- **Emissão de Cobranças:** Suporte a geração de chave Pix copia-e-cola, QR Code dinâmico e código de barras de boleto bancário.
- **Webhooks:** O endpoint `/api/payment-webhooks/asaas` implementa idempotência com transação no banco de dados para impedir conciliação duplicada do mesmo evento `PAYMENT_RECEIVED`.

---

## 3. MODO CONFIANÇA (TRUSTRELEASE 72H)
- Regra de negócio: Concede desbloqueio provisório de até 72 horas para óticas com faturas vencidas.
- **Trava de Segurança:** Exige justificativa e registra a data de concessão, permitindo apenas 1 liberação ordinária a cada 30 dias por contrato.
- A concessão não cancela nem estorna a dívida; apenas altera temporariamente o status de bloqueio para permitir a continuidade da venda no balcão.
