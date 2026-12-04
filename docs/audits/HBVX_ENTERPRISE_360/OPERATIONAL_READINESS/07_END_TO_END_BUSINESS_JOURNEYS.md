# 07 — JORNADAS DE NEGÓCIO PONTA A PONTA (END-TO-END)

Este documento avalia o comportamento transacional das **12 Jornadas Verticais de Negócio** exigidas pela Diretoria Executiva para a operação de uma ótica real.

---

### JORNADA A — CLIENTE ➔ ORÇAMENTO ➔ VENDA
- **Fluxo:** Atendente cadastra o cliente com sua receita oftalmológica, cria um orçamento com armação e lentes oftálmicas, aplica desconto e converte em venda no balcão.
- **Situação no Código:** O fluxo de ponta a ponta é sustentado pelas tabelas `Customers`, `Quotes`, `Sales` e `SaleItems`.
- **Pontos de Atenção:** Na conversão de Orçamento para Venda, o status do orçamento deve transitar atomicamente para `Converted` para impedir que o mesmo orçamento seja vendido duas vezes por operadores distintos em abas abertas simultâneas.

---

### JORNADA B — COMPRA ➔ ENTRADA ➔ ESTOQUE ➔ FINANCEIRO
- **Fluxo:** Recebimento de remessa do fabricante de armações com nota fiscal, conferência cega de quantidades, inclusão das peças no saldo da filial e geração de título no Contas a Pagar.
- **Situação no Código:** Coberto pelo módulo de Compras (`PurchaseOrders`, `SupplierInvoices`) e conciliação de divergências.
- **Efeito no Estoque:** A entrada física registra evento no `StockMovements` com atualização do saldo médio ponderado no Kardex.

---

### JORNADA C — TRANSFERÊNCIA DE MERCADORIAS ENTRE FILIAIS
- **Fluxo:** Loja Matriz envia 5 armações para a Filial Shopping.
- **Situação no Código:** A máquina de estados de `StockTransfer` implementa os status: `Requested ➔ Dispatched (Em Trânsito) ➔ Received ➔ Reconciled`.
- **Integridade:** As peças não somem nem duplicam no inventário consolidado durante o trânsito; o saldo da origem é debitado na expedição e o saldo de destino só é creditado após a conferência física no recebimento.

---

### JORNADA E — VENDA ➔ ORDEM DE SERVIÇO ➔ LABORATÓRIO ➔ ENTREGA
- **Fluxo:** Conclusão da venda óptica com geração de Ordem de Serviço (OS), envio para o laboratório de surfaçagem e montagem, conferência de dioptria e entrega ao paciente com recibo de garantia.
- **Situação no Código:** O controller `OpticalServiceOrdersController.cs` controla a transição de status (`Pendente ➔ Laboratorio ➔ Montagem ➔ Disponivel ➔ Entregue`).

---

### JORNADA K — ISOLAMENTO MULTI-TENANT EM OPERAÇÃO CONCORRENTE
- **Fluxo:** Ótica Visão Nobre (Tenant A) e Ótica Cristal (Tenant B) operando vendas, clientes e estoques no mesmo servidor.
- **Situação no Código:** O isolamento é forçado em 3 níveis:
  1. No banco: `TenantId` em todas as tabelas e Global Query Filter no EF Core.
  2. No backend: Filtro `TenantContextMiddleware` que rejeita requisições com divergência de claims no JWT.
  3. No frontend: LocalStorage e cookies separados por domínio/subdomínio.
- **Ressalva:** A resolução do Gate 1 (sessões isoladas no BFF) é pré-requisito indispensável para garantir a blindagem desse isolamento sob concorrência de rede.
