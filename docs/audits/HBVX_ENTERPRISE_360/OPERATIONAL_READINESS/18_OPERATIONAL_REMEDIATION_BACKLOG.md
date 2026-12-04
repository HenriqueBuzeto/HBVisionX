# 18 — BACKLOG EXECUTÁVEL DE SANEAMENTO OPERACIONAL (REMEDIATION BACKLOG)

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Finalidade:** Guia executável para aplicação dos patches corretivos na Etapa 2 e Etapa 3.

---

## 1. BACKLOG ORGANIZADO POR FLUXOS DE NEGÓCIO DA ÓTICA

### FLUXO 1: IDEMPOTÊNCIA E FINALIZAÇÃO DE VENDAS NO PDV
- **ID:** `TASK-OPS-001`
- **Módulo:** PDV & Caixa Balcão
- **Status:** **CONCLUÍDO (VERIFIED)** — Header `Idempotency-Key` repassado por UI/BFF, validado no backend C# e coberto por testes PostgreSQL de retry.
- **Problema:** O frontend Next.js não envia um `Idempotency-Key` explícito no cabeçalho HTTP ao finalizar a venda. O BFF não propaga esse cabeçalho, fazendo com que o backend C# gere um `Guid.NewGuid()`, quebrando a garantia de idempotência em caso de reenvio por queda de rede.
- **Arquivos Envolvidos:**
  - `app/api/_proxy/backendFetch.ts`
  - `features/pdv/workspace/PdvWorkspace.tsx`
  - `features/pdv/hooks/useSale.ts`
  - `backend/src/OticaSaas.Api/Controllers/SalesController.cs`
- **Severidade:** **Crítica**
- **Critério de Aceite:**
  1. A tela do PDV gera um UUID v4 estável quando o operador clica em "Finalizar Venda".
  2. O BFF repassa o header `Idempotency-Key` recebido para o backend C#.
  3. Se a requisição sofrer timeout e for reenviada com a mesma chave, o backend C# retorna a venda já finalizada (`ux_sale_idempotency_tenant_key`), sem duplicar recebíveis nem baixar estoque novamente.
- **Estimativa:** 4 horas.

---

### FLUXO 2: CONVERSÃO ATÔMICA DE ORÇAMENTO EM VENDA
- **ID:** `TASK-OPS-002`
- **Módulo:** Orçamentos & Comercial
- **Status:** **CONCLUÍDO (VERIFIED - GATE 06)** — Lock pessimista PostgreSQL `SELECT ... FOR UPDATE` nas transições Quote $\rightarrow$ SalesOrder e SalesOrder $\rightarrow$ Sale, OCC version guard, idempotência de negócio e cobertura de concorrência com 7 testes PostgreSQL reais aprovados (doc 06).
- **Problema:** A conversão de um orçamento em venda não possuía bloqueio de linha pessimista no momento da alteração de status, permitindo que dois vendedores convertessem o mesmo orçamento simultaneamente.
- **Arquivos Envolvidos:**
  - `backend/src/OticaSaas.Api/Controllers/SalesOrdersController.cs`
  - `backend/src/OticaSaas.Application/Modules/SalesOrders/Handlers/ConvertQuoteToSalesOrderCommandHandler.cs`
  - `backend/src/OticaSaas.Application/Modules/SalesOrders/Handlers/ConvertSalesOrderToSaleCommandHandler.cs`
  - `features/commercial/quotes/api.ts`
  - `features/commercial/sales-orders/api.ts`
  - `app/(app)/comercial/orcamentos/[id]/page.tsx`
  - `app/(app)/comercial/pedidos/[id]/page.tsx`
- **Severidade:** **Alta**
- **Critério de Aceite:**
  1. O método de conversão em C# executa dentro de transação com `SELECT * FROM quotes WHERE tenant_id = @tenantId AND id = @id FOR UPDATE`.
  2. Se o status já for `Converted`, a operação retorna o pedido/venda existente de forma idempotente sem duplicar linhas.
  3. O botão na tela do frontend exibe estado de loading e é desabilitado imediatamente contra duplo clique.

---

### FLUXO 3: RECONCILIAÇÃO DE ESTOQUE ENTRE VENDA E OS DE LABORATÓRIO
- **ID:** `TASK-OPS-003`
- **Módulo:** Ordens de Serviço & Laboratório
- **Status:** **CONCLUÍDO (VERIFIED - GATE 08)** — Reconciliação canônica implementada com o motor de estoque Enterprise V3: baixa física no Kardex (`StockMovementTypes.RemakeOut`) quando a lente/armação é fornecida pela ótica (`STORE`), rastreabilidade técnica sem baixa indevida quando sob garantia do laboratório (`LAB`), substituição de armação preservando snapshots históricos em `EventLog`, modal completo na UI de OS e suíte de testes PostgreSQL 8/8 aprovada.
- **Problema:** Quando uma OS é enviada para laboratório terceirizado e sofre remake (troca de bloco de lente por erro de montagem), a baixa de estoque do novo bloco não era rastreada com vínculo na OS original.
- **Arquivos Envolvidos:**
  - `backend/src/OticaSaas.Domain/Constants/StockMovementTypes.cs`
  - `backend/src/OticaSaas.Domain/Entities/OpticalServiceOrder.cs`
  - `backend/src/OticaSaas.Application/OS/UseCases/OpticalServiceOrderUseCases.cs`
  - `backend/src/OticaSaas.Application/OS/DTOs/OpticalServiceOrderDtos.cs`
  - `app/(app)/comercial/ordens-servico/[id]/page.tsx`
  - `backend/tests/OticaSaas.Api.Tests/Domain/OS/LaboratoryRemakeKardexIntegrationTests.cs`
- **Severidade:** **Média**
- **Critério de Aceite:**
  1. O registro de refação de serviço (Remake) exige especificação se a lente foi fornecida pela loja ou pelo laboratório.
  2. Se fornecida pela loja, dispara movimentação de baixa de avaria/refação no Kardex (`StockMovement`).
- **Estimativa:** 6 horas.

---

### FLUXO 3.1: GERAÇÃO REAL DE ORDEM DE SERVIÇO NA FINALIZAÇÃO DA VENDA (P0)
- **ID:** `TASK-OPS-006`
- **Módulo:** Venda ➔ Ordem de Serviço
- **Status:** **CONCLUÍDO (VERIFIED)** — Persistência atômica da `OpticalServiceOrder` dentro da transação principal no PostgreSQL, snapshots congelados, deduplicação de estoque garantida e testes de banco isolado aprovados.
- **Problema:** `SaleCompletionService.TriggerOSWorkflowAsync` é um mock que apenas atualiza flags na entidade `Sale`, sem persistir `OpticalServiceOrder`. Vendas com armações e lentes não geram OS para o laboratório.
- **Arquivos Envolvidos:**
  - `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`
  - `backend/src/OticaSaas.Application/OS/UseCases/OpticalServiceOrderUseCases.cs`
  - `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/OS/OpticalServiceOrderConfiguration.cs`
  - `backend/tests/OticaSaas.Api.Tests/Domain/Sales/SaleToOpticalServiceOrderIntegrationTests.cs`
- **Severidade:** **CRÍTICA (P0)**
- **Critério de Aceite:**
  1. Identificação precisa de produtos ópticos (lentes oftálmicas e armações) inspecionando o `ProductType` das entidades de catálogo, não apenas `sale.Items.Any()`.
  2. Invocação real do use-case de criação de OS (`IOpticalServiceOrderUseCases.CreateAsync`) persistindo a entidade `OpticalServiceOrder` vinculada ao `SaleId`.
  3. Transacionalidade: execução dentro da transação da venda ou via Outbox transacional com retry garantido.
  4. Vendas exclusivamente de acessórios (estojo, flanela) não devem exigir dados ópticos nem criar OS.
- **Estimativa:** 8 horas.

---

### FLUXO 4: BAIXA DE PARCELA DE CARNÊ COM ATUALIZAÇÃO DE LIMITE NO CRM
- **ID:** `TASK-OPS-004`
- **Módulo:** Financeiro & CRM de Crédito
- **Status:** **CONCLUÍDO (VERIFIED - GATE 07-B)** — Sincronização atômica pós-baixa/estorno, reconstituição autoritativa de exposição a partir de `financial_receivables` sob lock relacional, anti-overbooking entre filiais com `SELECT ... FOR UPDATE`, criação concorrente segura com `ON CONFLICT DO NOTHING`, eliminação de dupla exposição reserva $\rightarrow$ recebível e crediário PDV com suíte PostgreSQL 10/10 aprovada e regressão integral (846 testes) verde (doc 07B).
- **Problema:** A liquidação de um título a receber (`financial_receivable_payments`) não atualizava a disponibilidade de crédito corporativo do cliente no motor de crédito.
- **Arquivos Envolvidos:**
  - `backend/src/OticaSaas.Api/Controllers/FinancialController.cs`
  - `backend/src/OticaSaas.Application/Services/Credit/CustomerCreditEngineService.cs`
  - `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`
  - `backend/src/OticaSaas.Domain/Entities/FinancialReceivable.cs`
  - `backend/tests/OticaSaas.Api.Tests/Domain/Financial/FinancialCreditIntegrityIntegrationTests.cs`
- **Severidade:** **Média**
- **Critério de Aceite:**
  1. Ao registrar o pagamento do recebível (total ou parcial), o motor de crédito recalcula a exposição ativa do cliente.
  2. Proteção contra concorrência entre filiais via bloqueio pessimista `SELECT ... FOR UPDATE`.
  3. Abertura correta de títulos a receber para vendas a prazo no PDV sem inflar o caixa físico.

---

### FLUXO 5: SEGURANÇA DA INFRAESTRUTURA (GATES 0, 1 E 2)
- **ID:** `TASK-OPS-005`
- **Módulo:** Infraestrutura, Autenticação e SaaS
- **Problema:**
  - Next.js 14.2.0 vulnerável a DoS (CVE-2025-29927 e CVE-2025-30218).
  - Modo Confiança com tentativa inválida de índice no PostgreSQL.
  - Cookies de sessão JWT sem flags consistentes.
- **Arquivos Envolvidos:**
  - `package.json`
  - `lib/auth/sessionCookies.ts`
  - `backend/src/OticaSaas.Api/Services/TrustReleaseService.cs`
- **Severidade:** **Alta**
- **Critério de Aceite:**
  1. Next.js atualizado para a versão mínima segura `14.2.26`.
  2. Modo Confiança serializado via `SELECT ... FOR UPDATE` no C#.
  3. Cookies com `SameSite=Lax`, `HttpOnly=true` e renovação silenciosa em background.
- **Estimativa:** 5 horas.

---

## 2. ORDEM DE EXECUÇÃO RECOMENDADA

```
[Etapa 2: Fundação] ──> TASK-OPS-005 (Segurança, Next.js 14.2.26 e Sessões) [CONCLUÍDO]
        │
[Etapa 3: Módulos]  ──> TASK-OPS-006 (Geração REAL de OS na Venda - Prioridade P0) [CONCLUÍDO]
        │           ──> TASK-OPS-001 (Idempotência PDV de ponta a ponta) [CONCLUÍDO]
        │           ──> TASK-OPS-002 (Conversão Atômica Orçamento ➔ Venda com Lock) [CONCLUÍDO]
        │           ──> TASK-OPS-004 (Baixa Financeira ➔ Limite no CRM) [CONCLUÍDO]
        │           ──> TASK-OPS-003 (Reconciliação OS Laboratório ➔ Kardex) [CONCLUÍDO]
        │
[Etapa 4: Homologação]──> Gate 09-B: Provisionamento e Isolamento de 2 Óticas Sintéticas [CONCLUÍDO]
        │           ──> Gate 09-C: Execução Chromium Playwright 13/13 PASS [CONCLUÍDO]
        │           ──> Gate 09-D: Auditoria de Asserções & Roteiro Exploratório da Diretoria [CONCLUÍDO]
        │
[Etapa 5: Piloto]   ──> Liberação de Piloto Comercial com Clientes Reais [AGUARDANDO DECISÃO DA DIRETORIA]
```
