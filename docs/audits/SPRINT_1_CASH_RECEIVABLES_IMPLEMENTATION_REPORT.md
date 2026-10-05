# SPRINT 1 - Cash, Receivables, and Reversals Implementation Report

Este relatório documenta as alterações realizadas no backend da stack **ÓticaSaaS** para concluir a **Sprint 1**, focando na segurança operacional das movimentações de caixa, baixa em lote (FIFO) e rastreabilidade transacional.

---

## 1. Arquivos Criados e Modificados

### 1.1. Camada de Domínio (Entities)
*   **[NEW] [IdempotencyRecord.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/IdempotencyRecord.cs)**: Entidade que armazena chaves de idempotência, status de processamento, payloads e hashes de requisições.
*   **[NEW] [ReceivablePayment.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ReceivablePayment.cs)**: Entidade relacional mestre para registrar as baixas efetuadas.
*   **[NEW] [ReceivablePaymentAllocation.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ReceivablePaymentAllocation.cs)**: Mapeamento de quanto foi direcionado a cada parcela (FIFO), possibilitando estornos retroativos sem erros.
*   **[NEW] [ReceivablePaymentReversal.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ReceivablePaymentReversal.cs)**: Entidade de estornos para manter a verdade contábil (não-destrutiva).
*   **[MODIFY] [CashMovement.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/CashMovement.cs)**: Adicionados campos `Category` (cash / electronic), `TerminalId` e `CorrelationId`.
*   **[MODIFY] [FinancialReceivable.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/FinancialReceivable.cs)**: Adicionado campo `Version` para controle de concorrência.

### 1.2. Camada de Infraestrutura e Persistência
*   **[NEW] [IIdempotencyService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Common/IIdempotencyService.cs)** & **[IdempotencyService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/IdempotencyService.cs)**: Serviço de gerenciamento de idempotência persistido em banco de dados.
*   **[NEW] [IdempotencyRecordConfiguration.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/IdempotencyRecordConfiguration.cs)**, **[ReceivablePaymentConfiguration.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ReceivablePaymentConfiguration.cs)**, **[ReceivablePaymentAllocationConfiguration.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ReceivablePaymentAllocationConfiguration.cs)**, **[ReceivablePaymentReversalConfiguration.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/ReceivablePaymentReversalConfiguration.cs)**: Mapeamentos fluentes do EF Core para o PostgreSQL.
*   **[MODIFY] [AppDbContext.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs)**: Adicionados novos `DbSet<>` e registrado o mapeamento de concorrência.

### 1.3. Camada de API (Controllers e Filtros)
*   **[NEW] [RequireActiveCashSessionAttribute.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Attributes/RequireActiveCashSessionAttribute.cs)**: Filtro de ação para barrar operações críticas (baixa, estorno, sangria, suprimento) se não houver um caixa aberto.
*   **[MODIFY] [FinancialController.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/FinancialController.cs)**:
    *   Injetado `IIdempotencyService`.
    *   Adicionado o endpoint `POST /api/financial/receivables/pay-batch` (com `SELECT ... FOR UPDATE` real do Postgres e alocação FIFO).
    *   Adicionado o endpoint `POST /api/financial/receivables/payments/{paymentId}/reverse` (estorno retroativo e lançamento reverso no caixa).
    *   Mapeado DTOs correspondentes.
    *   Registrado no DI em `Program.cs`.

---

## 2. Endpoints Implementados

### 2.1. Baixa em Lote / FIFO
*   **Rota**: `POST /api/financial/receivables/pay-batch`
*   **Headers**:
    *   `X-Idempotency-Key` (obrigatório, UUID)
    *   `X-Tenant-Id` (obrigatório)
    *   `X-Branch-Id` (obrigatório)
    *   `X-Terminal-Id` (opcional)
    *   `X-Correlation-Id` (opcional)
*   **Validações**:
    *   Exige caixa ativo (`[RequireActiveCashSession]`).
    *   Rejeita pagamentos que excedam o somatório do saldo devedor das parcelas enviadas (`400 BadRequest`).
    *   Lógica FIFO: Distribui o valor pago ordenando as parcelas pela data de vencimento.
    *   Concorrência: Aplica lock no Postgres via `SELECT * ... FOR UPDATE` síncrono.
    *   Idempotência: Bloqueia chaves repetidas e payloads diferentes (`409 Conflict`).

### 2.2. Estorno Contábil (Não-Destrutivo)
*   **Rota**: `POST /api/financial/receivables/payments/{paymentId}/reverse`
*   **Validações**:
    *   Não apaga o registro original. Cria lançamento de `ReceivablePaymentReversal` e insere `CashMovement` com valor negativo.
    *   Restaura o saldo original das parcelas usando as alocações físicas gravadas (`ReceivablePaymentAllocation`).
    *   Impedimento de estorno duplo (`409 Conflict`).

---

## 3. Testes Automatizados Executados
Os seguintes casos de teste integrados foram implementados em **[ReceivablesSprint1Tests.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/ReceivablesSprint1Tests.cs)**:

1.  **Baixa FIFO Proporcional**: Validou a partilha exata de um pagamento de R$ 250,00 sobre 3 parcelas de R$ 100,00 (duas quitadas, uma com saldo de R$ 50,00).
2.  **Separação Pix vs Dinheiro**: Validou que transações eletrônicas geram `Category = electronic` e não inflam a gaveta física contada no caixa, enquanto dinheiro afeta o saldo físico.
3.  **Controle de Idempotência**: Bloqueio de cliques concorrentes com a mesma chave e erro `409` caso o payload seja adulterado.
4.  **Estorno e Lançamento Reverso**: Validou o retorno das parcelas ao status e saldo originais com base no histórico de alocações.

---

## 4. Checklist de Critérios de Aceite

- [x] O sistema bloqueia baixas e estornos se o operador não tiver sessão de caixa aberta.
- [x] O algoritmo FIFO distribui valores proporcionalmente da parcela mais antiga para a mais nova.
- [x] Lógica de estorno reconstrói o saldo a partir da tabela relacional de alocação, sem recalcular FIFO.
- [x] Idempotência com chaves persistidas no banco e hashes de controle.
- [x] Integração de Pix e Cartões no caixa como movimentações eletrônicas sem inflar a gaveta.
- [x] SELECT FOR UPDATE real disparado nativamente pelo Postgres na transação.
- [x] Build verde e testes passando com sucesso.
