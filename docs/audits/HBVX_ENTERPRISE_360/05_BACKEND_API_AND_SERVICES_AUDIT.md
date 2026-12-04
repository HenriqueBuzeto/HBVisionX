# 05 — AUDITORIA DE APIS BACKEND E SERVIÇOS

**Total de Controllers REST:** 132  
**Framework:** ASP.NET Core (.NET 10)  
**Padrão:** RESTful com DTOs tipados, filtros de autorização `[RequirePermission]` e injeção de dependência.

---

## 1. CONTROLADORES PRINCIPAIS

### 1.1. PLATAFORMA SAAS & ADMINISTRAÇÃO CEO
- `AdminCeoControlPlaneController.cs`: Endpoints corporativos para criação de tenants, concessão de descontos e liberação emergencial.
- `AdminBillingController.cs`: Gestão de competências, reemissão de boletos e consulta ao status da assinatura.
- `PaymentWebhooksController.cs`: Ponto de entrada público para webhooks do Asaas, com validação de token de webhook e proteção contra reprocessamento concorrente.

### 1.2. MÓDULOS OPERACIONAIS DE ÓTICA
- `SalesController.cs` e `PdvController.cs`: Registro de vendas, conferência de estoque em tempo real e geração de contas a receber.
- `InventoryController.cs` e `StockTransfersController.cs`: Controle de saldos por filial, transferências entre lojas e acerto de inventário.
- `OpticalServiceOrdersController.cs`: Manipulação das OSs com dados de dioptria (esférico, cilíndrico, eixo, DNP e adição).

---

## 2. GOVERNANÇA DE BANCO E CONCORRÊNCIA
Todos os endpoints que alteram valores financeiros ou saldos de estoque utilizam:
1. `IsConcurrencyToken` no EF Core para evitar sobreescrita acidental em cliques simultâneos.
2. Transações explícitas `BeginTransactionAsync` quando múltiplas tabelas são afetadas (ex: Venda + Caixa + Baixa de Estoque).
