# Auditoria Financeiro Operacional

Este documento apresenta o mapeamento completo e análise de conformidade do módulo **Financeiro Operacional** do ERP SaaS para Óticas, identificando entidades, fluxos, componentes existentes e lacunas técnicas antes do início do desenvolvimento da FASE 3.

---

## 1. Entidades Financeiras Existentes (Backend)

Atualmente, existem duas entidades principais persistidas no banco de dados, configuradas no `AppDbContext` e com tabelas correspondentes criadas via migração (`AddMinimalFinancialArAp`):

### A. FinancialReceivable (Contas a Receber)
Representa títulos e valores a receber provenientes de vendas ou lançamentos manuais.
- **Campos**:
  - `Id` (Guid, PK)
  - `TenantId` (Guid, Herdado de `TenantEntity`)
  - `BranchId` (Guid, FK -> `Branch`)
  - `CustomerId` (Guid?, FK -> `Customer`, Nullable)
  - `Description` (string)
  - `Amount` (decimal)
  - `IssueDate` (DateOnly)
  - `DueDate` (DateOnly)
  - `PaidDate` (DateOnly?, Nullable)
  - `Status` (string: `'open'`, `'paid'`, `'overdue'`, `'canceled'`)
  - `Source` (string: `'migration'`, `'manual'`, `'sale'`)
  - `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `DeletedAt` (Campos de auditoria)
- **Restrições de Banco (Check Constraints)**:
  - `ck_financial_receivables_status`: `"status" IN ('open', 'paid', 'overdue', 'canceled')`
  - `ck_financial_receivables_source`: `"source" IN ('migration', 'manual', 'sale')`

### B. FinancialPayable (Contas a Pagar)
Representa títulos e obrigações a pagar a fornecedores ou despesas manuais.
- **Campos**:
  - `Id` (Guid, PK)
  - `TenantId` (Guid, Herdado de `TenantEntity`)
  - `BranchId` (Guid, FK -> `Branch`)
  - `SupplierId` (Guid?, FK -> `Supplier`, Nullable)
  - `Description` (string)
  - `Amount` (decimal)
  - `IssueDate` (DateOnly)
  - `DueDate` (DateOnly)
  - `PaidDate` (DateOnly?, Nullable)
  - `Status` (string: `'open'`, `'paid'`, `'overdue'`, `'canceled'`)
  - `Source` (string: `'migration'`, `'manual'`, `'sale'`)
  - `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `DeletedAt` (Campos de auditoria)
- **Restrições de Banco (Check Constraints)**:
  - `ck_financial_payables_status`: `"status" IN ('open', 'paid', 'overdue', 'canceled')`
  - `ck_financial_payables_source`: `"source" IN ('migration', 'manual', 'sale')`

---

## 2. Controllers e Endpoints Existentes

Atualmente, **não existem** controllers, commands, queries ou endpoints específicos para a gestão operacional de `FinancialReceivable` e `FinancialPayable`. Os controllers existentes no contexto financeiro/faturamento referem-se a:
- `FinanceCashSessionsController.cs`: Controle de abertura, movimentação, fechamento e sangria/suprimento de sessões de caixa (`CashSession` e `CashMovement`).
- `FinanceSubscriptionsController.cs` e `FinanceSubscriptionInvoicesController.cs`: Controle de planos, faturas e assinaturas do próprio tenant (nível SaaS/administrativo da plataforma).

---

## 3. Estrutura Frontend Existente (Next.js)

Tanto o módulo de finanças operacionais quanto o cadastro de fornecedores possuem apenas páginas estruturais de rascunho (placeholders):
- `app/(app)/financeiro/page.tsx`: Dashboard financeiro estático exibindo três cards zerados (`Contas a receber (30 dias)`, `Contas a pagar (30 dias)`, `Saldo previsto`) sem integração com API.
- `app/(app)/fornecedores/page.tsx`: Exibe um componente `EmptyState` indicando que a funcionalidade está em construção.

---

## 4. Integrações e Relacionamentos Atuais

### A. Relação com Vendas (Sales/PDV)
- Durante a finalização de uma venda (`SaleCompletionService.cs`), os dados de pagamento são inseridos em `SalePayment`.
- Contudo, **nenhum** lançamento em `FinancialReceivable` é criado de forma automática para refletir a venda.
- Não há vínculo estrutural na entidade `FinancialReceivable` para referenciar o ID da venda (`SaleId`), embora a restrição de banco suporte o valor `'sale'` para a coluna `source`.

### B. Relação com Movimentações de Caixa (Cash Movements)
- Ao finalizar a venda, o serviço cria registros em `CashMovement` vinculando as formas de pagamento em dinheiro, PIX, débito ou crédito ao caixa físico (`CashSession`).
- Não há qualquer ligação entre as movimentações do caixa e o status de liquidação/pagamento dos títulos a receber ou pagar.

### C. Relação com Cancelamento de Vendas
- O cancelamento de vendas (`CancelSaleCommandHandler.cs`) estorna o estoque e gera movimentações de saída (`Type = "out"`) em `CashMovement` para estornar os valores recebidos no caixa.
- No entanto, se um contas a receber tivesse sido gerado pela venda, ele não seria atualmente cancelado ou estornado, pois o fluxo de cancelamento ignora entidades financeiras.

---

## 5. Lacunas Identificadas (Gaps)

1. **Vínculo da Venda**: Falta uma propriedade `SaleId` na entidade `FinancialReceivable` para permitir a rastreabilidade e estorno de contas a receber gerados a partir de vendas do PDV.
2. **Automação de Recebíveis**: O fluxo de vendas finalizadas precisa disparar a criação de títulos a receber. Lançamentos em dinheiro/PIX/débito devem ser gerados como pagos (`status = "paid"`) e movimentações a prazo (ex: crediário ou parcelado) devem ficar abertas (`status = "open"`).
3. **Estorno de Recebíveis**: Ao cancelar uma venda, qualquer lançamento financeiro correspondente deve ter seu status atualizado para `"canceled"`.
4. **CRUD de Contas a Pagar e Receber**: Inexistência de handlers, controllers e telas para gerenciar (criar, liquidar, editar, excluir) contas a pagar/receber de forma manual.
5. **Fluxo de Caixa**: Ausência de consolidação em tempo real do saldo previsto e realizado baseado na soma de `CashMovement` (realizado) e contas a pagar/receber abertas (previsto).

---

## 6. Riscos e Recomendações

- **Risco de Duplicidade de Lançamentos**: A criação de recebíveis gerados automaticamente pelas vendas pode colidir com as movimentações diretas de caixa (`CashMovement`) se não houver clara distinção conceitual (caixa físico x títulos financeiros).
  - *Recomendação*: Manter `CashMovement` estritamente ligado às movimentações físicas da sessão de caixa (dinheiro/PIX imediato), enquanto `FinancialReceivable` consolida a receita total da ótica.
- **Risco de Integridade no Cancelamento**: Permitir o cancelamento de vendas sem anular títulos já liquidados ou abertos gerará inconsistência nos saldos de contas da empresa.
  - *Recomendação*: Garantir que o cancelamento de uma venda mude o status do contas a receber associado para `"canceled"`.
- **Risco de Desempenho no Fluxo de Caixa**: Consultas dinâmicas pesadas de fluxo de caixa varrendo todas as tabelas transacionais podem degradar a performance à medida que o banco cresce.
  - *Recomendação*: Usar índices adequados nas chaves compostas `(tenant_id, branch_id, status, due_date)`.
