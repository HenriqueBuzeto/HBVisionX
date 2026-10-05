# Relatório de Encerramento - Fase 4, Sprint 3: Relatório de Estoque

**Data:** 2026-06-23  
**Autor:** Antigravity AI  
**Status:** CONCLUÍDO ✅  

---

## 1. Endpoints Criados

- `GET /api/reports/stock`
  - **Filtros Suportados:**
    - `branchId` (Guid?) - Filtro por filial.
    - `categoryId` (Guid?) - Filtro por categoria do produto.
    - `supplierId` (Guid?) - Filtro por fornecedor.
    - `productId` (Guid?) - Filtro por produto específico.
    - `stockStatus` (string?) - Filtro por status (`low` = baixo estoque, `out` = estoque zerado, `normal` = adequado).
    - `startDate` (DateTimeOffset?) - Data de início do período analítico.
    - `endDate` (DateTimeOffset?) - Data de término do período analítico.

---

## 2. Regras de Cálculo e Consistência

1. **tenantId e branchId:**
   - O endpoint exige autenticação e obtém o `TenantId` e o `UserId` a partir das Claims do Token JWT.
   - O escopo de filial é validado e resolvido via `BranchScopeResolver`.
2. **Fórmula de Custo e Venda Sem Valores Inventados:**
   - `totalStockCostValue` = Soma de `PhysicalQty * Cost`. Se `Cost` for nulo, assume `0`.
   - `totalStockSaleValue` = Soma de `PhysicalQty * Price`. Se `Price` for nulo, assume `0`.
3. **Regra Temporária de Fornecedor (Supplier via JSONB):**
   - **Nota Técnica:** O filtro por `supplierId` analisa o JSON `fornecedores` no campo `Attributes` de `Product`. Esta é uma solução temporária até existir relacionamento relacional `ProductSupplier` em sprints futuras.
4. **Regra de Estoque Mínimo:**
   - Obtém o estoque mínimo a partir do campo `estoque.estoqueMinimo` de `Product.Attributes`.
   - Caso não esteja cadastrado, assume o fallback de `5` unidades.
   - A resposta da API indica explicitamente a origem do valor de estoque mínimo (`custom` vs `fallback` via campo `minimumStockSource`).
5. **Cálculo da Curva ABC:**
   - Baseado exclusivamente em vendas com status `completed`.
   - Ordena os produtos de forma decrescente pela receita total gerada (`LineTotal` de `SaleItem`).
   - Classificação:
     - **A:** Até 80% do faturamento acumulado.
     - **B:** Acima de 80% até 95%.
     - **C:** Acima de 95%.
   - Se o produto não possuir nenhuma venda no período, ele é omitido da classificação da Curva ABC.
6. **Giro de Estoque:**
   - Calcula a quantidade vendida, a data da última venda (`lastSaleDate`), o estoque atual e a contagem de dias sem venda (`daysWithoutSale`).
   - Se nunca vendeu, `lastSaleDate` retorna nula e `daysWithoutSale` é calculado desde a data de criação do produto (`CreatedAt`).
7. **Movimentações:**
   - Agrupadas por tipo (entradas, saídas, ajustes, transferências) com base no campo `MovementType` de `StockMovement`.

---

## 3. Interface Desenvolvida

Criada a rota `/relatorios/estoque` (`app/(app)/relatorios/estoque/page.tsx`):
- **Painel de Filtros Glassmorphic**: Filtros elegantes de data, filial, categoria, fornecedor, produto e status de estoque.
- **KPI Cards**: Quantidade total de itens, valor total a custo, valor total a venda, baixo estoque, estoque zerado e sem giro.
- **Gráficos Recharts**:
  - *Curva ABC*: Gráfico de linha que exibe o percentual acumulado dos produtos.
  - *Movimentações de Estoque*: Gráfico de barras com a proporção de movimentações (quantidade vs operações).
  - *Distribuição do Estoque Crítico*: Gráfico de pizza indicando a proporção de produtos zerados vs abaixo do mínimo.
- **Tabelas de Detalhamento**:
  - Tabela da Curva ABC.
  - Tabela de Giro de Estoque.
  - Tabela de Estoque Crítico (com a indicação de origem do mínimo).
  - Tabela de Últimas Movimentações.
- **Exportação**: CSV client-side contendo todas as seções unificadas de forma estruturada.

---

## 4. Testes Executados e Pendências

- Desenvolvido o script de testes `test-reports-stock.ps1` executado para validar a integridade dos cálculos, filtros (incluindo JSONB) e restrições de tenant.
- **Pendências:** Nenhuma. Todos os critérios de aceitação foram atendidos.
