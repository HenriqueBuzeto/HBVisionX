# Relatório de Encerramento — FASE 4: SPRINT 4
Relatório de Clientes

Este documento consolida a especificação, as regras de cálculo, a documentação da solução temporária e o status de homologação da Sprint 4 (Relatório de Clientes).

---

## 1. Endpoint Criado

`GET /api/reports/customers`

### Filtros Suportados
- `startDate` e `endDate` (DateTimeOffset?) - Período de criação do cliente e de compras.
- `branchId` (Guid?) - Scoping por filial.
- `customerGroupId` (Guid?) - Grupo de associação do cliente.
- `tagId` (Guid?) - ID da tag do cliente.
- `originId` (Guid?) - Origem do cliente.
- `professionId` (Guid?) - Profissão do cliente.
- `agreementId` (Guid?) - ID do convênio (mapeado para `InsuranceId`).
- `status` (string?) - Status do cliente (`active` / `inactive` / `delinquent`).

---

## 2. Regras de Negócio e Cálculos

### Clientes Ativos vs Inativos
- **Cliente Ativo:** Cliente não deletado (`DeletedAt == null`) com pelo menos uma venda com status `completed` nos últimos 90 dias OU cliente com data de criação (`CreatedAt`) nos últimos 90 dias.
- **Cliente Inativo:** Cliente não deletado sem nenhuma venda com status `completed` nos últimos 90 dias.
  - **Faixas de Inatividade (mutuamente exclusivas):**
    - `31-60` dias sem compras.
    - `61-90` dias sem compras.
    - `91-180` dias sem compras.
    - `181+` dias sem compras.

### KPIs Consolidados
- `totalActive`: Quantidade total de clientes classificados como ativos.
- `newCustomers`: Contagem de clientes criados dentro do período de data selecionado.
- `averageTicket`: Total arrecadado em vendas completas no período dividido pelo número de vendas completas no período (Definição de Ticket Médio por Venda no período).
- `totalInactive`: Quantidade total de clientes classificados como inativos.
- `totalDelinquent`: Contagem de clientes com pelo menos um título em `FinancialReceivable` com status `open` e data de vencimento (`DueDate`) menor que hoje (data atual).
- `totalCreditUtilized`: Soma do saldo devedor restante (`RemainingAmount`) de todos os recebíveis com status `open` de todos os clientes no escopo.

### Segmentação RFM Simplificada
Classificação calculada dinamicamente com base nas vendas completas históricas:
- **VIP:** `>= 5` compras e gasto total acumulado `>= R$ 1.000,00`.
- **Frequente:** `>= 3` compras.
- **Ocasional:** `1` a `2` compras.
- **Inativo:** `0` compras históricas ou sem compras há mais de 180 dias.

---

## 3. Regra Temporária para Profissão e Origem

Como a modelagem relacional de `Customer` não contém campos estruturados para `ProfessionId` e `OriginId` no banco de dados, implementamos um mapeamento dinâmico sem a necessidade de migrações estruturais nesta sprint:
1. O endpoint resolve o ID de profissão/origem buscando o correspondente registro nas tabelas `professions` ou `origins` para obter o `Name`.
2. A filtragem é executada no banco e em memória por meio de comparação normalizada (tudo em caixa baixa, sem espaços sobressalentes) contra os arrays `Tags` e o campo `Notes` do cliente.

> [!WARNING]
> **Recomendação Futura:** A filtragem por Tags e Notes pode gerar falsos positivos. Para a versão de produção definitiva, recomenda-se a criação de uma migration adicionando `Customer.ProfessionId` e `Customer.OriginId` como chaves estrangeiras.

---

## 4. Estrutura do Frontend

A rota `/relatorios/clientes` foi criada em `app/(app)/relatorios/clientes/page.tsx` contendo:
- **Painel de Filtros Avançados**: Totalmente responsivo para sincronização das dimensões.
- **Cards de KPIs**: Exibição limpa em Glassmorphism.
- **Gráficos Interativos (Recharts)**:
  - Distribuição por Origem (Pie Chart).
  - Distribuição por Grupo (Bar Chart).
  - Razão Ativos vs Inativos (Pie Chart).
  - Classificação RFM (Bar Chart).
- **Tabelas de Detalhamento**:
  - Top Clientes por Faturamento.
  - Recorrência e Frequência de compra (dias médios entre compras).
  - Listagem de Inatividade por faixas.
  - Listagem detalhada de inadimplência (valores vencidos e data do último pagamento).
- **Exportador CSV**: Geração instantânea de planilhas formatadas client-side.

---

## 5. Status de Homologação

- **Acesso à API Segura**: Bloqueio 401 sem autenticação funcional.
- **Branch Scope**: Scoping por filial e isolamento do Tenant garantido via middleware.
- **Filtros e KPIs**: Validados.
- **Build Frontend**: Compilando sem erros de lint ou dependências.
- **Build Backend**: Compilando sem erros.
