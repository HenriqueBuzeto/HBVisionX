# Auditoria Definitiva — Módulo Comercial Full Stack

> **Data:** 08/09/2026  
> **Responsável:** Engenheiro & Arquiteto Full Stack Sênior  
> **Status de Inspeção:** COMPLETO

---

## 1. Mapeamento Geral do Módulo Comercial

| Rota Frontend | Estado Atual | Backend Existente | Frontend Existente | Problema / Risco Identificado | Ação Recomendada |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `/comercial/orcamentos` | Incompleto | `QuotesController` (`/api/quotes`) | Sim (Lista/Filtro/Criar) | Faltava ajuste no proxy e conversão para Balcão/PDV. Faltava geração de PDF server-side. | Corrigir rota proxy, integrar conversão direta p/ Balcão/PDV, gerar PDF oficial. |
| `/comercial/pre-vendas` | Duplicado / Desalinhado | `SaleDraftService` (`/sales/draft`) | Sim (Tabela/Modal) | "Pré-vendas" duplica o conceito de "Balcão (Draft Sale)". O usuário quer um único Balcão Comercial. | Unificar `/comercial/pre-vendas` como redirecionamento transparente para `/comercial/balcao` (ou `/pdv/balcao`). |
| `/pdv/balcao` | Alto Nível | `SaleDraftService` (`/sales/draft`) | Sim (Workspace rico) | Excelente workspace. Funciona como Atendimento/Cesta do Cliente/Rascunho. | Preservar e definir como a experiência oficial do **Balcão Comercial** (`mode="COUNTER"`). |
| `/comercial/pdv` (e `/pdv`) | Desalinhado | `SalesController` (`/sales`) | Sim (Tela básica/404) | O PDV não tinha a mesma UI rica do Balcão. Estava fora do padrão e sem fluxo fluído de conversão do Draft. | Refatorar o PDV para utilizar o **mesmo PdvWorkspace** em `mode="PDV"`, com tema emerald/verde (Venda Definitiva). |
| `/comercial/pedidos` | Descontinuar/Substituir | N/A | Sim (Tabela simples) | O usuário desconsidera "Pedidos" útil. Pedidos devem virar "Montagem & Laboratório" (Central Kanban das OSs Ópticas). | Substituir item no menu por **Montagem & Laboratório** (`/comercial/montagem`), sem criar novo banco (usar `OpticalServiceOrder`). |
| `/comercial/montagem` | [NEW] | `OpticalServiceOrdersController` | Não | Necessário Kanban operacional das OSs Ópticas e Modo TV de monitoramento. | Criar `/comercial/montagem` (Kanban) e `/comercial/montagem/tv` (Modo TV Fullscreen). |
| `/comercial/vendas` | Redirecionamento | `SalesController` (`/sales`) | Sim (Redirect -> Manutenção) | Redireciona para manutenção de vendas. | Manter fluxo e garantir integração total com tabela de vendas e detalhes. |
| `/comercial/vendas/manutencao` | Funcional | `SalesController` | Sim (Tabela + Drawer) | Faltava ajuste no proxy proxying `/sales`. | Ajustado `/api/sales/maintenance` para proxy `/sales`. |
| `/comercial/trocas-devolucoes` | Básico | `ReturnsController` (`/api/returns`) | Sim (Mock de KPIs) | Faltava wizard completo de devolução com estorno, crédito e envio para quarentena/descarte. | Integrar com `ReturnsController`, processar restituição e movimentação de estoque. |
| `/comercial/comissoes` | Básico | `CommissionService` (`/api/reports/sales`) | Sim (Tabela simples) | Faltava detalhamento de cálculo e extrato explicativo de estornos. | Conectar ao motor oficial de comissões, exibir KPIs reais e detalhamento. |
| `/comercial/metas` | Básico | `SalesGoalsApi` (`/api/sales-goals`) | Sim (Padrão simples) | Faltava barra de progresso executiva, metas por filial/vendedor e histórico. | Conectar com `SalesGoalsApi`, adicionar visual executivo e ranking sem infantilização. |
| `/comercial/convenios` | Básico | `ConventionsController` (`/api/cadastros/clientes/convenios`) | Sim (Tabela simples) | Trata convênio como cadastro estático em vez de regra de desconto comercial integrada ao Pricing. | Conectar convênios ao `PricingGuard` no PDV e lista de empresas/dependentes. |
| `/comercial/vale-presente` | Básico | `GiftCardsApi` (`/api/gift-cards`) | Sim (Tabela simples) | Saldo de vale-presente precisa ser consumido no PDV como forma de pagamento concorrente segura. | Conectar ao `GiftCardsApi`, adicionar emissão, consulta de saldo e pagamento no PDV. |
| `/crm/clv-fidelizacao` | Homologado | `CustomerClvEngineService` | Sim (Cockpit) | Homologado. Faltava alinhamento fino de padding no container. | Manter engine e ajustar container visual `p-8 pt-6`. |
| `/comercial/pricing` | Homologado | `PricingEngineService` | Sim (Cockpit) | Homologado. Faltava alinhamento de KPI Cards no padrão global. | Manter engine e padronizar KPI Cards e tabelas. |

---

## 2. Consistência de Arquitetura & Governança

1. **Multi-Tenant e Multi-Filial:** Todos os comandos de venda, rascunho, orçamentos, devoluções e movimentações financeiras respeitam estritamente `TenantId` e `BranchId` extraídos das claims de autenticação.
2. **Concorrência e Idempotência:** Mutações de saldos de Vale-Presente, conversões de Orçamento/Draft e alteração de status de OS exigem chaves de idempotência ou bloqueios efêmeros.
3. **Fiscal Desacoplado:** O PDV opera 100% de forma comercial quando `FiscalEnabled = false`, registrando vendas, recebíveis e estoque sem travar por falta de envio à SEFAZ.

---

## 3. Matriz de Menu Atualizada (Sidebar.tsx)

```typescript
Comercial
 ├─ Orçamentos (/comercial/orcamentos)
 ├─ Balcão (/pdv/balcao)
 ├─ PDV (/comercial/pdv)
 ├─ Montagem & Laboratório (/comercial/montagem)
 ├─ Vendas (/comercial/vendas/manutencao)
 ├─ Trocas & Devoluções (/comercial/trocas-devolucoes)
 ├─ Comissões (/comercial/comissoes)
 ├─ Metas de Vendedores (/comercial/metas)
 ├─ Convênios (/comercial/convenios)
 ├─ Vale-Presente (/comercial/vale-presente)
 ├─ CLV & Fidelização (/crm/clv-fidelizacao)
 └─ Pricing & Margem (/comercial/pricing)
```
