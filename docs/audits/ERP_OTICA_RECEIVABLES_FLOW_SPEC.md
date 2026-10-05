# ERP ÓticaSaaS - Receivables & Payment Allocation Logic (Contas a Receber)

Este documento especifica a modelagem relacional, arquitetura transacional e controle de concorrência para o módulo de contas a receber e baixa inteligente de parcelas (FIFO).

---

## 1. Arquitetura Transacional e Prevenção de Concorrência

Para evitar duplicidade de recebimentos causada por cliques múltiplos no PDV, latência de rede ou tentativas de baixa concorrentes para o mesmo cliente, o backend deve implementar garantias rígidas na camada de persistência.

```
                  [ Requisição POST /api/financial/receivables/pay-batch ]
                                            |
                              +-------------+-------------+
                              |   Valida Idempotency Key  |  --> Consulta tabela IdempotencyRecord
                              +-------------+-------------+
                                            |
                            +---------------+---------------+
                            | Inicia Transação do Banco     |
                            | (DbContext.Database.BeginTx)  |
                            +---------------+---------------+
                                            |
                        +-------------------+-------------------+
                        | Lock Pessimista Real nas Parcelas     |
                        | (SELECT FOR UPDATE ou RowVersion Tkn) |
                        +-------------------+-------------------+
                                            |
                                 +----------+----------+
                                 | Executa Algoritmo   |
                                 | FIFO de Alocação    |
                                 +----------+----------+
                                            |
                               +------------+------------+
                               | Insere Registros Fis.   |
                               | (Payment & Allocations) |
                               +------------+------------+
                                            |
                              +-------------+-------------+
                              | Commit Transação          |
                              +---------------------------+
```

### 1.1. Lock Pessimista Real e Controle de Concorrência
*   **Implementação EF Core**: O uso conceitual de `.TagWith("SELECT_FOR_UPDATE")` deve ser traduzido no backend por uma execução SQL bruta (`FromSqlRaw` ou usando DbCommand Interceptors para reescrever a query gerada com `FOR UPDATE` no PostgreSQL), ou alternativamente utilizar a propriedade `RowVersion` (byte array/Token de Concorrência) com controle de exceção de concorrência (`DbUpdateConcurrencyException`) e lógica de retry automática.
*   **Tabela `IdempotencyRecord`**: Persistida em banco de dados para evitar reprocessamento em caso de reinicialização de containers da API.

---

## 2. Modelagem Relacional de Recebimentos e Idempotência (Não-Destrutiva)

A rastreabilidade dos recebimentos não deve depender de campos de log desestruturados. Em vez disso, o banco de dados armazena o histórico em tabelas relacionais dedicadas.

### 2.1. Entidade `IdempotencyRecord`
*   `Id` (Guid, PK)
*   `TenantId` (Guid, FK)
*   `BranchId` (Guid, FK)
*   `UserId` (Guid, FK)
*   `IdempotencyKey` (Varchar 100) - Chave de idempotência enviada pela tela
*   `Route` (Varchar 250) - Endpoint chamado (ex: `/api/financial/receivables/pay-batch`)
*   `RequestHash` (Varchar 64) - Hash SHA256 do payload recebido para garantir consistência
*   `ResponsePayload` (Text) - Cópia serializada da resposta original para reenvio síncrono
*   `CreatedAt` (DateTimeOffset)
*   `ExpiresAt` (DateTimeOffset) - Expiração programada (sugerido: 24 horas)

### 2.2. Entidade `ReceivablePayment`
Registra a transação de pagamento em si.
*   `Id` (Guid, PK)
*   `TenantId` (Guid, FK)
*   `BranchId` (Guid, FK)
*   `CustomerId` (Guid, FK)
*   `PaymentDate` (DateTimeOffset)
*   `AmountPaid` (Decimal) - Valor total entregue pelo cliente
*   `PaymentMethod` (Varchar) - Dinheiro, Pix, Cartão Crédito, etc.
*   `CashSessionId` (Guid, FK) - Vinculação obrigatória ao caixa ativo
*   `CreatedBy` (Guid, FK) - Operador do caixa
*   `TerminalId` (Guid)

### 2.3. Entidade `ReceivablePaymentAllocation`
Registra como o valor total do pagamento foi distribuído entre as parcelas (FIFO).
*   `Id` (Guid, PK)
*   `ReceivablePaymentId` (Guid, FK para `ReceivablePayment`)
*   `FinancialReceivableId` (Guid, FK para `FinancialReceivable`)
*   `AllocatedAmount` (Decimal) - Valor destinado a esta parcela
*   `PreviousRemainingAmount` (Decimal) - Saldo da parcela antes deste pagamento
*   `NewRemainingAmount` (Decimal) - Saldo da parcela após este pagamento

---

## 3. Registro Proporcional no Caixa

Para garantir que o fluxo de caixa do dia e os relatórios financeiros consolidem todas as formas de pagamento corretas:

1.  **Dinheiro**: Gera registro físico em `CashMovement` (Tipo: `input`, Categoria: `cash`). Afeta diretamente o **Saldo Físico de Gaveta**.
2.  **Pix e Cartão**: Gera registro eletrônico em `CashMovement` (Tipo: `input`, Categoria: `electronic`). **Não** afeta o Saldo Físico de Gaveta, mas integra as tabelas de fechamento contábil e conciliação para prestação de contas no final do dia.
3.  **Rollback**: Qualquer falha de gravação ou inconsistência no processamento gera reversão atômica imediata das tabelas no banco de dados.
