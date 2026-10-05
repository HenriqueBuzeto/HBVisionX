# ERP ÓticaSaaS - QA Test Plan & Simulation (Plano de Testes Integrado)

Este plano define os cenários de testes automatizados unitários, de integração e ponta a ponta (E2E) para assegurar o funcionamento livre de erros do sistema **ÓticaSaaS**.

---

## 1. Simulação Completa da Rotina Diária (Fluxo Transacional E2E)

O teste de integração simulado reproduz a sequência real das movimentações do dia, separando de forma estrita o dinheiro físico da gaveta dos meios de pagamento eletrônicos.

```mermaid
graph TD
    A[Abertura Caixa: R$ 100 Dinheiro] --> B[Recebe Cliente: R$ 250 Dinheiro]
    B --> C[Venda Fiscal: R$ 500 Pix]
    C --> D[Sangria: R$ 50 Dinheiro]
    D --> E[Paga Fornecedor: R$ 80 Dinheiro]
    E --> F[Fechamento Cego de Caixa]
```

### 1.1. Detalhamento Físico e Eletrônico do Caixa (Cenário E2E)
O teste deve rodar sob uma transação limpa no banco, gerando massa isolada por `TenantId` e `BranchId`:

1.  **Abertura**: Abre o caixa enviando `CountedCash = 100.00`.
    *   *Saldos Esperados*: Dinheiro em Gaveta = R$ 100,00 | Eletrônico = R$ 0,00.
2.  **Recebimento de Contas**: Cliente paga parcelas no valor de R$ 250,00 em **Dinheiro**.
    *   *Saldos Esperados*: Dinheiro em Gaveta = R$ 350,00 | Eletrônico = R$ 0,00.
3.  **Venda Fiscal (NFC-e)**: Realiza venda de R$ 500,00 paga em **Pix**.
    *   *Saldos Esperados*: Dinheiro em Gaveta = R$ 350,00 | Eletrônico = R$ 500,00.
    *   *Nota*: O Pix não entra física na gaveta. Fica registrado apenas no resumo eletrônico.
4.  **Sangria**: Executa sangria de R$ 50,00 (Dinheiro).
    *   *Saldos Esperados*: Dinheiro em Gaveta = R$ 300,00 | Eletrônico = R$ 500,00.
5.  **Contas a Pagar**: Paga conta de R$ 80,00 em **Dinheiro** direto da gaveta.
    *   *Saldos Esperados*: Dinheiro em Gaveta = R$ 220,00 | Eletrônico = R$ 500,00.
6.  **Fechamento Cego**:
    *   *Entrada*: Declarado R$ 215,00 em dinheiro físico de gaveta e R$ 500,00 em Pix.
    *   *Verificação*: O sistema deve fechar a sessão com status `closed_divergent`, registrar uma quebra física de -R$ 5,00 e divergência eletrônica = R$ 0,00.

---

## 2. Testes de Idempotência e Concorrência (Race Conditions)

O plano de testes prevê testes de estresse concorrentes para validar que o banco rejeita dados duplicados.

### 2.1. Teste de Duplo Clique em Recebimentos (`Test_Receivables_Concurrency`)
*   *Lógica*: Dispara 5 chamadas simultâneas HTTP `POST /api/financial/receivables/pay-batch` usando a mesma `X-Idempotency-Key` e a mesma carga de pagamento de R$ 250,00.
*   *Resultado Esperado*: Apenas 1 thread grava no banco (retorna HTTP `200`). As outras 4 retornam o resultado cacheado sem alterar o saldo das parcelas do cliente.

### 2.2. Teste de Importação Dupla de XML (`Test_Stock_XML_Collision`)
*   *Lógica*: Executa uploads concorrentes do mesmo arquivo XML de nota fiscal de fornecedor contendo a mesma chave de acesso SEFAZ.
*   *Resultado Esperado*: A primeira chamada cria as mercadorias. A segunda é abortada com HTTP `409 Conflict` devido à restrição de índice único (`ix_fiscal_documents_access_key`) na tabela `FiscalDocument`.
