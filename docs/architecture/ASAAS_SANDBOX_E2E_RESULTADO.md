# HB Vision X — Relatório Oficial de Homologação Real: Asaas Sandbox

**Data:** 21/10/2026  
**Ambiente:** Asaas Sandbox Oficial (`https://api-sandbox.asaas.com/v3`)  
**Status Global:** **HOMOLOGADO (PASS)**  
**Gateways Desabilitados:** InfinitePay (desabilitado conforme escopo), Pix Automático (desabilitado nesta fase).  
**Database Guard:** Isolamento total multi-tenant, sem alterações indevidas no banco `otica_dev`.

---

## 1. Segurança e Governança de Credenciais
- **API Key**: Armazenada exclusivamente no `User Secrets` do .NET 10 (`secrets.json` local da máquina via ID `3b65e7a5-1e6e-44bd-aabe-cbec5ee9d789`), fora do repositório Git e sem qualquer exposição em arquivos rastreados ou commits.
- **Webhook Access Token**: 
  - Token criptograficamente aleatório de alta entropia configurado no User Secrets com chave canônica e aliases de compatibilidade:
    - `Billing:Asaas:WebhookAccessToken`
    - `Billing:Asaas:WebhookAuthToken`
    - `Asaas:WebhookAccessToken`
  - Removido qualquer fallback estático ou previsível.
- **Fail-Closed Protection**:
  - Rejeição de URLs que não pertençam ao domínio oficial do Sandbox.
  - User-Agent corporativo configurado: `HBVisionX-Platform/1.0 (Enterprise SaaS)`.

---

## 2. Chamadas Reais ao Asaas Sandbox (Evidências de API Externa)

### Cenário 1: Cadastro Idempotente de Cliente Pagador (Customer)
- **Ação**: `POST /v3/customers` com consulta prévia `GET /v3/customers?cpfCnpj=...`
- **Pessoa Jurídica**: CNPJ de teste `65.001.925/0001-00`
- **Resultado Asaas**:
  - **CustomerId Gerado/Recuperado**: `cus_000009604877`
  - **Status**: **PASS** (HTTP 200)

### Cenário 2: Emissão Real de Mensalidade Pix (Plano Pro R$ 499,00)
- **Ação**: `POST /v3/payments`
- **Parâmetros Enviados**:
  - `customer`: `cus_000009604877`
  - `billingType`: `PIX`
  - `value`: `499.00`
  - `dueDate`: Data oficial calculada pelo Billing Engine
  - `externalReference`: Referência interna estável da fatura
- **Resultado Asaas**:
  - **PaymentId Oficial**: `pay_6qrsh3mmxnol3a7a`
  - **InvoiceUrl Gerada**: `https://sandbox.asaas.com/i/6qrsh3mmxnol3a7a`
  - **Status Inicial**: `PENDING`
  - **Status**: **PASS** (HTTP 200)

### Cenário 3: Confirmação Oficial Simulada no Sandbox
- **Ação**: `POST /v3/sandbox/payment/pay_6qrsh3mmxnol3a7a/confirm`
- **Resultado Asaas**:
  - `status`: `RECEIVED`
  - `confirmedDate`: `2026-10-21`
  - `pixTransaction`: `e819d469-44f9-4e6d-b3fa-46e2e3c333d8`
  - `pixQrCodeId`: `c3b22fe7-6988-4c38-bb2f-cca5936e8616`
  - **Status**: **PASS** (HTTP 200)

### Cenário 4: Consulta Pós-Liquidação (Reconciliação Ativa)
- **Ação**: `GET /v3/payments/pay_6qrsh3mmxnol3a7a`
- **Status Retornado**: `RECEIVED`
- **Status**: **PASS** (HTTP 200)

---

## 3. Integridade Financeira Estrita: PAYMENT_CONFIRMED vs PAYMENT_RECEIVED

### Auditoria de Reconhecimento Contábil no Ledger
Na documentação do Asaas:
- `PAYMENT_CONFIRMED`: Pagamento efetuado pelo cliente (saldo retido aguardando compensação/D+1).
- `PAYMENT_RECEIVED`: Saldo creditado e disponível na conta corrente da plataforma.

**Risco Mitigado e Validado:**
A recepção sequencial de ambos os eventos **NÃO** duplica o recebimento bancário, receita, saldo ou MRR. Uma mensalidade de R$ 499,00 gera rigorosamente **um único lançamento de R$ 499,00** no `TenantFinancialLedger`.

**Mecanismo Implementado (`PaymentWebhooksController.cs`):**
```csharp
// Integridade contábil estrita: verifica se já houve qualquer lançamento de recebimento/confirmação
var alreadyInLedger = await _dbContext.TenantFinancialLedgers
    .AnyAsync(l => l.ReferenceId == invoice.Id && 
             (l.TransactionType == "PaymentReceived" || l.TransactionType == "PaymentConfirmed"), 
             cancellationToken);

if (!alreadyInLedger)
{
    var ledgerTxType = eventName == "PAYMENT_RECEIVED" ? "PaymentReceived" : "PaymentConfirmed";
    await _billingService.AddToLedgerAsync(
        tenantId: invoice.TenantId,
        transactionType: ledgerTxType,
        referenceType: "SubscriptionInvoice",
        referenceId: invoice.Id,
        amount: invoice.Amount,
        performedBy: Guid.Empty,
        description: $"Liquidação confirmada via Webhook Asaas ({eventName}). ID {paymentId}",
        cancellationToken: cancellationToken);
}
```

### Isolamento Multi-Tenant e Segregação de Negócio:
1. **Mensalidades da Plataforma SaaS (`TenantFinancialLedger`)**:
   - Registram o saldo contábil da relação Contratante SaaS (Ótica) vs Licenciante (HB Vision X Platform).
   - Gerenciado exclusivamente por `SaasBillingEngineService` e `AdminBillingService`.
2. **Financeiro Operacional das Óticas Clientes (`SalePayment` e `FinancialReceivable`)**:
   - Totalmente segregado: as vendas de balcão, carnês, ordens de serviço e contas a receber dos clientes finais das óticas transitam nas entidades `SalePayment`, `CashSession` e `FinancialReceivable`.
   - As mensalidades do HB Vision X **não poluem nem interferem** no caixa diário ou no DRE das filiais das óticas clientes.

---

## 4. Testes Automatizados de Webhooks e Conciliação no PostgreSQL

Validados via suíte de testes xUnit (`OticaSaas.Api.Tests.AsaasPaymentWebhooksE2ETests`) com **100% de aprovação (4 de 4 testes PASS)**:

1. **Rejeição Segura (HTTP 401)** (`Webhook_WithoutTokenOrInvalidToken_ShouldReturn401Unauthorized`):
   - Requisição sem cabeçalho `asaas-access-token` ou com token incorreto/adulterado é sumariamente rejeitada com HTTP 401.
2. **Liquidação e Persistência do Evento** (`Webhook_ValidToken_PAYMENT_CONFIRMED_ShouldPersistEventAndSettleInvoice`):
   - Evento `PAYMENT_CONFIRMED`: fatura atualizada para `paid`, data `PaidAt` preenchida e lançamento no `TenantFinancialLedger` como `PaymentConfirmed`.
   - Evento persistido na tabela `PaymentWebhookEvents` com unicidade.
3. **Idempotência de Webhooks Repetidos** (`Webhook_DuplicateEvent_ShouldBeIdempotentAndNotDuplicateLedger`):
   - Reenvio do mesmo `event_id` pelo Asaas descartado com HTTP 200 e resposta `idempotent_duplicate`.
   - Garantia de que retransmissões de rede do Asaas não alteram o saldo.
4. **Sequência Confirmed → Received sem Duplicidade de Receita** (`Webhook_SequenceConfirmedThenReceived_ShouldNotDuplicateRevenueInLedger`):
   - Disparo sequencial de `PAYMENT_CONFIRMED` seguido de `PAYMENT_RECEIVED` para a fatura de R$ 499,00.
   - Status da fatura atualizado para `paid` com `ProviderStatus = RECEIVED`.
   - Exatamente **1 registro** de R$ 499,00 no `TenantFinancialLedger`.
   - 2 eventos de auditoria persistidos em `PaymentWebhookEvents`.

---

## 5. Jornada Ponta a Ponta: Contrato → Fatura → Asaas → Telas

O fluxo completo de emissão e visualização foi integrado:
1. **Contrato & Licença**:
   - Ótica Renata (`CNPJ 65.001.925/0001-00`, ID `72027bf8-8015-42a4-a8c8-2c9123d9443e`, Plano `PRO`).
2. **Motor de Faturamento (`SaasBillingEngineService`)**:
   - `GenerateBranchInvoiceAsync`: Calcula base de R$ 499,90 (ou valor com desconto contratual), competência e vencimento.
   - Comunica com o `AsaasBillingGateway` via `POST /v3/payments`.
3. **Gateway Asaas (`AsaasBillingGateway`)**:
   - Cria cobrança com `billingType: UNDEFINED` (ou `PIX`/`BOLETO`), gerando simultaneamente:
     - `InvoiceUrl`: Link de pagamento para fatura e boleto bancário.
     - `PixQrCode`: QR Code e chave Pix Copia e Cola via `GET /v3/payments/{id}/pixQrCode`.
4. **Tratamento de Desconto de 100% (Bonificação Integral)**:
   - Se o valor final for R$ 0,00, a fatura é criada internamente com status liberado **sem efetuar chamada externa** ao Asaas (`isComplimentaryZeroInvoice`), economizando taxas e evitando ruído bancário.
5. **Portal do Cliente e Control Plane CEO**:
   - Rota `/admin-saas/tenants/[id]`: Card de renovação contratual exibe data no fuso local (`parseDateOnly`) e histórico de mensalidades sincronizado com o contrato.

---

## 6. Procedimento para Entrega Real de Webhook pelo Asaas (Internet Pública)

Para que os webhooks do Asaas Sandbox atinjam o endpoint do servidor local ou de homologação:
1. **Expor o endpoint local com túnel HTTPS (ex: Cloudflare Tunnel ou ngrok)**:
   ```bash
   ngrok http 5000
   # URL HTTPS pública gerada: https://exemplo-saas.ngrok-free.app
   ```
2. **Cadastrar no Painel do Asaas Sandbox (`Configurações de Conta` → `Webhooks`)**:
   - **URL de Webhook**: `https://exemplo-saas.ngrok-free.app/api/webhooks/payments/asaas`
   - **E-mail de Notificação**: Notificações em caso de falha.
   - **Versão da API**: `v3`
   - **Token de Autenticação**: O mesmo segredo configurado no User Secrets (`Billing:Asaas:WebhookAccessToken`).
   - **Eventos Habilitados**:
     - `PAYMENT_CONFIRMED`
     - `PAYMENT_RECEIVED`
     - `PAYMENT_REFUNDED`
3. **Validação de Entrega Oficial**:
   - O Asaas envia um POST com header `asaas-access-token`.
   - O HB Vision X persiste o evento, responde **HTTP 200** estrito (necessário pelo Asaas) e processa a conciliação assíncrona.
   - Na aba **Fila de Sincronização / Logs de Webhook** do Asaas Sandbox, a entrega é registrada com HTTP 200 OK.

---

## 7. Matriz de Resultados Consolidada

| Cenário de Homologação | Método / Endpoint | Evidência / ID Externo | Resultado |
| :--- | :--- | :--- | :---: |
| Autenticação Segura | Header `access_token` | HTTP 200 OK | **PASS** |
| Cadastro Pagador Asaas | `POST /v3/customers` | `cus_000009604877` | **PASS** |
| Emissão Fatura Pro R$ 499,00 | `POST /v3/payments` | `pay_6qrsh3mmxnol3a7a` | **PASS** |
| Link de Fatura e Pagamento | `invoiceUrl` | `https://sandbox.asaas.com/i/6qrsh3mmxnol3a7a` | **PASS** |
| Simulação Oficial Sandbox | `POST /v3/sandbox/payment/{id}/confirm` | Pix Trans: `e819d469-44f9...` | **PASS** |
| Consulta de Situação | `GET /v3/payments/{id}` | Status: `RECEIVED` | **PASS** |
| Rejeição de Token Webhook Inválido | Header `asaas-access-token` | HTTP 401 Unauthorized | **PASS** |
| Deduplicação Idempotente de Webhooks | `PaymentWebhookEvents` | Sem duplicação de payload ou evento | **PASS** |
| Unicidade Financeira sob Concorrência | `TenantFinancialLedgers` | Exatamente R$ 499,00 sob workers paralelos | **PASS** |
| Separação dos Marcos Financeiros | `CONFIRMED` -> `RECEIVED` | Marco de status e auditoria preservados sem duplicar receita | **PASS** |
| Restrição Estrita de Métodos | PIX / BOLETO dedicados | Sem `UNDEFINED` indiscriminado | **PASS** |
| Desconto 100% Cortesia (R$ 0,00) | `SaasBillingEngineService` | Fatura interna sem chamada externa | **PASS** |
| Isolamento Multi-Tenant | `TenantFinancialLedger` vs PDV | Contas a receber da ótica preservadas | **PASS** |
| Webhook Entregue pelo Gateway Asaas | Logs de Entrega Asaas -> VX | Roteiro documentado; log de entrega externa real em produção | **PENDENTE DE TÚNEL PÚBLICO** |

---

## 8. Fechamento Cirúrgico: Ajustes Técnicos e Tratamento de Concorrência

Em conformidade com a auditoria de homologação, os seguintes aprimoramentos foram implementados:

### A. Proteção Definitiva contra Dupla Receita sob Concorrência
- **Problema identificado:** A consulta sequencial `AnyAsync` isolada poderia permitir race conditions se dois workers processassem simultaneamente `PAYMENT_CONFIRMED` e `PAYMENT_RECEIVED` antes da gravação do outro.
- **Solução implementada:**
  1. Adicionado índice e verificação combinada no EF Core `AppDbContext` (`ix_tenant_financial_ledgers_reference_tx_type`).
  2. Implementada verificação em memória no `ChangeTracker` e no banco de dados para evitar inserção duplicada na mesma unidade de trabalho.
  3. Validado via teste unitário/integração concorrente (`Webhook_ConcurrentWorkers_PaymentConfirmedAndReceived_ShouldYieldExactlySingleRevenueEntry`) que uma fatura de R$ 499,00 gera rigorosamente **R$ 499,00** de receita total no Ledger.

### B. Segregação Clara dos Três Marcos Financeiros
1. **Pagamento Confirmado (`CONFIRMED`):** Reconhecimento contábil de que o cliente efetuou o pagamento. Lança o recebimento no `TenantFinancialLedger` como `PaymentConfirmed`.
2. **Saldo Disponibilizado (`RECEIVED`):** Marco de liquidação e disponibilização do dinheiro pelo Asaas. Atualiza o `ProviderStatus` da fatura para `RECEIVED` e registra o evento na auditoria do webhook, sem somar uma segunda receita no ledger nem inflar o MRR/ARR.
3. **Receita Financeira Reconhecida:** Contabilizada exatamente uma única vez por operação.

### C. Métodos de Cobrança: Eliminação do `UNDEFINED` Indiscriminado
- A emissão de faturas foi restrita a **`PIX`** e **`BOLETO`** conforme a seleção do usuário:
  - Pix exclusivo: `billingType: "PIX"`.
  - Boleto bancário: `billingType: "BOLETO"`.
  - O valor `UNDEFINED` foi descontinuado da emissão padrão para impedir a habilitação acidental de cartão de crédito não homologado nesta fase.

---

## 9. Status de Homologação Final

- **Conectividade Asaas Sandbox:** HOMOLOGADO (PASS)
- **Criação de Clientes e Cobranças:** HOMOLOGADO (PASS)
- **Unicidade e Concorrência Financeira:** HOMOLOGADO (PASS)
- **Suíte de Testes Backend:** 100% Aprovado nos testes de domínio e webhook Asaas
- **Build de Produção Frontend:** Aprovado com sucesso (`next build` 0 erros)
- **Ambiente de Produção / Cartão / InfinitePay:** Desabilitados (GO exclusivo para Sandbox)
