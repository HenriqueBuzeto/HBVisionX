# Plano de Implementação: Financeiro Operacional (FASE 3)

Este plano detalha as alterações necessárias no backend e frontend do ERP SaaS para Óticas para construir a infraestrutura do módulo **Financeiro Operacional**.

---

## 1. Alterações no Banco de Dados (EF Core Migrations)

Precisamos adicionar o campo `SaleId` na entidade `FinancialReceivable` para estabelecer o vínculo com as vendas.

### Mudança na Entidade `FinancialReceivable.cs`
Adicionar o campo e a propriedade de navegação:
```csharp
public Guid? SaleId { get; set; }
public Sale? Sale { get; set; }
```

### Mudança na Configuração `FinancialReceivableConfiguration.cs`
Adicionar o mapeamento da chave estrangeira e índice:
```csharp
builder.HasIndex(x => new { x.TenantId, x.SaleId })
    .HasDatabaseName("ix_financial_receivables_tenant_sale_id");

builder.HasOne(x => x.Sale)
    .WithMany()
    .HasForeignKey(x => x.SaleId)
    .OnDelete(DeleteBehavior.Cascade);
```

Uma nova migração (`AddSaleIdToFinancialReceivable`) será criada e executada.

---

## 2. Backend - Endpoints e CQRS

Implementaremos os seguintes endpoints no backend na rota `/api/financial`:

### A. Contas a Receber (Receivables)
- `GET /api/financial/receivables` - Listar com filtros de status, vencimento, cliente e filial (Paginado).
- `POST /api/financial/receivables` - Criação manual de recebível.
- `PUT /api/financial/receivables/{id}` - Edição manual de recebível.
- `POST /api/financial/receivables/{id}/pay` - Baixar/liquidar título (mudar status para `paid` e preencher `PaidDate`).
- `DELETE /api/financial/receivables/{id}` - Excluir logicamente (`DeletedAt`).

### B. Contas a Pagar (Payables)
- `GET /api/financial/payables` - Listar com filtros de status, vencimento, fornecedor e filial (Paginado).
- `POST /api/financial/payables` - Criação manual de contas a pagar.
- `PUT /api/financial/payables/{id}` - Edição manual de contas a pagar.
- `POST /api/financial/payables/{id}/pay` - Baixar/liquidar título.
- `DELETE /api/financial/payables/{id}` - Excluir logicamente.

### C. Fluxo de Caixa e Dashboard
- `GET /api/financial/cash-flow` - Retornar dados agregados por período (entradas e saídas reais baseadas em `CashMovement` e previsto baseado em vencimentos de `FinancialReceivable` e `FinancialPayable`).
- `GET /api/financial/dashboard/kpis` - KPIs consolidados (Recebido hoje, a receber hoje, vencidos, contas pagas/abertas).

---

## 3. Integração com o Fluxo de Venda (PDV)

### A. Finalização de Venda (`SaleCompletionService.cs`)
Ao completar uma venda, criar registros em `FinancialReceivable` na mesma transação de banco de dados:
- Para pagamentos em **Dinheiro**, **PIX**, ou **Débito**:
  - Criar `FinancialReceivable` com `status = "paid"`, `PaidDate = DateOnly.FromDateTime(DateTime.UtcNow)` e `source = "sale"`.
- Para pagamentos em **Crédito** (Cartão de Crédito) ou **Parcelado/Crediário**:
  - Criar `FinancialReceivable` com `status = "open"`, `source = "sale"`. A data de vencimento (`DueDate`) deve ser calculada apropriadamente (ex: D+30 para crédito, ou datas customizadas).

### B. Cancelamento de Venda (`CancelSaleCommandHandler.cs`)
Ao cancelar uma venda, buscar todos os registros em `FinancialReceivable` onde `SaleId == sale.Id`:
- Atualizar o status de todos os recebíveis associados para `"canceled"`.

---

## 4. Frontend - Interface do Usuário

Desenvolver as telas sob a rota `/financeiro`:
- **Dashboard Financeiro** `/financeiro`: KPIs interativos, gráfico de fluxo de caixa previsto vs realizado, e faturamento por método de pagamento.
- **Contas a Receber** `/financeiro/receber`: Tabela com filtros avançados, ações de liquidação rápida e cadastro manual.
- **Contas a Pagar** `/financeiro/pagar`: Gestão de despesas e compras com fornecedores.
- **Gestão de Fornecedores** `/cadastros/fornecedores` (ou `/fornecedores` conforme estrutura atual): Cadastro, listagem e edição de fornecedores (`Supplier`).

---

## 5. Plano de Testes Runtime (Automação de Testes)

Criaremos um script PowerShell `/test-financial-flow.ps1` que executará o seguinte fluxo e validará o comportamento no banco de dados:
1. Logar no sistema e obter token.
2. Criar uma venda draft e adicionar itens.
3. Adicionar pagamentos (dinheiro e crediário/a prazo).
4. Finalizar venda.
5. **Verificação 1**: Garantir que as linhas correspondentes foram criadas em `financial_receivables` com os status corretos (`paid` para dinheiro, `open` para a prazo).
6. Cancelar a venda finalizada.
7. **Verificação 2**: Garantir que os recebíveis associados à venda foram marcados como `canceled`.
8. Criar um contas a pagar manualmente e baixá-lo.
9. **Verificação 3**: Garantir alteração de status para `paid` e preenchimento de `paid_date`.
