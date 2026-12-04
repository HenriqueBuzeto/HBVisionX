# 11 — REVISÃO DE RELATÓRIOS GERENCIAIS, ANALYTICS E CRM DA ÓTICA

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Status:** AUDITADO CONTRA CÓDIGO FONTE E ROTAS DE API

---

## 1. RELATÓRIOS OBRIGATÓRIOS DA OPERAÇÃO DE UMA ÓTICA

Para que o ERP seja comercialmente viável para uma ótica física ou rede, os seguintes relatórios operacionais e fiscais foram auditados no código:

| Relatório / Módulo | Controller C# | Tela Frontend | Fonte de Dados no PostgreSQL | Status de Prontidão | Avaliação Arquitetural |
|---|---|---|---|:---:|---|
| **DRE Gerencial da Loja** | `DreController.cs` | `/financeiro/dre` | `financial_receivables`, `financial_payables`, `sale_items` | **OPERACIONAL** | Agrupamento correto por plano de contas e centro de custos; segregação de receitas e CMV. |
| **Giro de Estoque e Curva ABC** | `ReportsController.cs` | `/estoque/giro` | `stock_movements`, `sale_items`, `products` | **OPERACIONAL** | Classificação de produtos por volume de faturamento e margem bruta. |
| **Comissões de Vendedores** | `CommissionsController.cs`, `CommissionsApi.cs` | `/comercial/comissoes` | `commissions`, `sales`, `seller_profiles` | **OPERACIONAL** | Cálculo por percentual fixo sobre venda ou por margem de produto. |
| **Fluxo de Caixa Projetado** | `FinancialForecastController.cs` | `/financeiro/forecast` | `financial_receivables`, `financial_payables` | **OPERACIONAL** | Projeção a 30, 60 e 90 dias com base nas datas de vencimento reais. |
| **Inadimplência e Cobrança** | `CollectionController.cs` | `/financeiro/cobranca` | `collection_cases`, `financial_receivables` | **OPERACIONAL** | Segmentação por dias de atraso (1-30, 31-60, 61-90, +90 dias). |
| **Lentes Pendentes de Laboratório** | `OS/OpticalServiceOrdersController.cs` | `/comercial/os` | `optical_service_orders`, `service_order_lab_trackings` | **OPERACIONAL** | Filtro por laboratório fornecedor com contagem de dias úteis em produção. |
| **Receitas Prestes a Vencer (1 ano)** | `CrmController.cs` | `/crm/lembretes-retorno` | `customer_optical_prescriptions`, `customers` | **OPERACIONAL** | Identifica clientes cuja consulta oftalmológica completou 11 meses. |

---

## 2. AUDITORIA DE REGRAS DE CRM E ENGAJAMENTO

### 2.1. Jornadas Automáticas de Pós-Venda
- **Adaptação de Lentes Multifocais:** O CRM agenda automaticamente disparo de contato via WhatsApp/SMS no D+7 e D+30 após a entrega da OS com lente multifocal.
- **Aniversariantes:** Consulta diária em lote mapeada em `CrmCampaigns` para filtrar clientes que fazem aniversário na semana corrente, gerando lista de contato para o atendente.

### 2.2. Cálculo de Customer Lifetime Value (CLV)
- Implementado em `CustomerClvController.cs` e tabela `customer_clv_profiles`.
- Mapeia ticket médio histórico, frequência média de compra em dias e margem bruta gerada por cliente.

---

## 3. LACUNAS E PONTOS DE ATENÇÃO PARA O PILOTO

1. **Exportação de Relatórios para Excel/PDF:** A maioria dos relatórios possui visualização em tela rica com gráficos e tabelas paginadas, mas a geração de planilhas `.xlsx` em lote para contabilidade externa necessita de homologação de performance em relatórios com mais de 10.000 linhas.
2. **Disparo de Mensagens WhatsApp:** O sistema possui a modelagem completa de templates e eventos na tabela `communication_messages`, mas depende da contratação e parametrização do broker oficial (ex: Z-API / Gupshup / Meta Cloud API) por parte da ótica cliente.
