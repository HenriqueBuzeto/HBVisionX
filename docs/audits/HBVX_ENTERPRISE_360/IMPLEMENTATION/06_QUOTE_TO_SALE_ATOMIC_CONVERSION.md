# HB VISION X — RELATÓRIO TÉCNICO DE IMPLEMENTAÇÃO E HOMOLOGAÇÃO (GATE 06)
## Conversão Atômica e Protegida contra Concorrência: Orçamento → Pedido de Venda → PDV → Venda

- **Data / Timestamp:** 26 de Outubro de 2026
- **Branch:** `patch/ops-quote-to-sale-atomic-conversion`
- **Branch Base:** `patch/gate-05a-sale-os-acceptance` (Commit base: `4cdacd0`)
- **Snapshot Histórico Protegido:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Achado Prioritário Remediado:** `HBVX-OPS-002` (Conversão concorrente e duplicação de pedidos e vendas no balcão)
- **Nível / Autoria:** Principal ERP Software Architect · Staff .NET Engineer · PostgreSQL Transaction & Concurrency Architect · Senior Next.js Engineer · Enterprise QA Lead

---

### 1. SUMÁRIO EXECUTIVO

Em conformidade rigorosa com o **Parecer Sênior do Gate 05-A** e as diretrizes do **Prompt 06**, foi implementada e comprovada a solução definitiva para o fluxo comercial do **HB Vision X**:

$$\text{Cliente} \longrightarrow \text{Orçamento (Quote)} \xrightarrow{\text{Transição 1 (FOR UPDATE)}} \text{Pedido de Venda (SalesOrder)} \xrightarrow{\text{Transição 2 (FOR UPDATE)}} \text{Venda Draft (Sale)} \longrightarrow \text{PDV Checkout (SaleCompletionService)}$$

A vulnerabilidade crítica `HBVX-OPS-002` permitia que requisições concorrentes ou duplo-clique no balcão convertessem o mesmo orçamento múltiplas vezes, gerando pedidos duplicados e vendas concorrentes no PDV com potencial colisão de estoque e distorção financeira.

A intervenção implementou travas pessimistas reais no PostgreSQL (`SELECT ... FOR UPDATE`), verificação atômica de documentos pré-existentes, concorrência otimista (OCC Version) como defesa em profundidade, isolamento multi-branch/multi-tenant, promoção segura de prospects para clientes reais, propagação de idempotência de ponta a ponta (`Idempotency-Key`), preservação estrita de preços e snapshots, e conexão fluida com a interface Next.js 15.

---

### 2. MAPEAMENTO ARQUITETURAL DO FLUXO NO CÓDIGO

| Etapa | Endpoint HTTP / Permissão | Handler / Serviço | Mecanismo de Concorrência & Transação |
|---|---|---|---|
| **Transição 1** (Quote $\rightarrow$ SalesOrder) | `POST /api/sales-orders/from-quote`<br>RBAC: `Quotes.Edit` | `ConvertQuoteToSalesOrderCommandHandler` | Transação explícita com `SELECT ... FROM quotes WHERE tenant_id = @tenantId AND id = @quoteId FOR UPDATE`. OCC Version guard + detecção de idempotência de SourceQuote. |
| **Transição 2** (SalesOrder $\rightarrow$ Sale) | `POST /api/sales-orders/{id}/convert-to-sale`<br>RBAC: `Sales.Create` | `ConvertSalesOrderToSaleCommandHandler` | Transação explícita com `SELECT ... FROM sales_orders WHERE tenant_id = @tenantId AND id = @orderId FOR UPDATE`. Validação de SourceOrderId e idempotência de venda draft. |
| **Finalização PDV** (Sale $\rightarrow$ Completed) | `POST /api/sales/{id}/complete`<br>RBAC: `Sales.Create` | `SaleCompletionService` (Homologado Gate 05-A) | `SELECT ... FROM sales FOR UPDATE`. Baixa física no Kardex e geração atômica de `OpticalServiceOrder` quando exigido por receita médica. |

---

### 3. CAUSA RAIZ E ESTRATÉGIA TRANSACIONAL DE LOCKS

#### Causa Raiz Original:
1. **Janela de Corrida na Leitura:** Ambos os operadores liam o orçamento/pedido com status elegível (`open`/`accepted`/`draft`). Enquanto um operador processava e antes de chamar o `SaveChangesAsync()`, o segundo operador lia o mesmo registro ainda não alterado.
2. **Ausência de Lock Pessimista no Banco:** A leitura padrão do EF Core gerava um `SELECT` comum sem lock compartilhado ou exclusivo no PostgreSQL, permitindo escritas concorrentes desordenadas.
3. **Falta de Idempotência Natural no Domínio:** Não havia correlação física rígida indexada e consultada antes da criação do novo documento.

#### Solução Enterprise Implementada:
1. **Pessimistic Locking com Aquisição Ordenada:**
   - Na Transição 1, o lock é adquirido via `SELECT * FROM quotes WHERE tenant_id = @tenantId AND id = @quoteId FOR UPDATE`.
   - Na Transição 2, o lock é adquirido via `SELECT * FROM sales_orders WHERE tenant_id = @tenantId AND id = @orderId FOR UPDATE`.
   - O lock enfileira qualquer requisição concorrente até que a primeira transação efetue `COMMIT` ou `ROLLBACK`.
2. **Defesa em Profundidade (Double-Check + OCC):**
   - Assim que o lock é liberado para a segunda transação, ela relê o estado imediato do registro. Se `Status == Converted`, ela identifica o documento já gerado e o retorna de forma idempotente sem duplicar o registro.
   - Caso a versão recebida pelo cliente divirja da versão atualizada do banco, é disparada `ConcurrencyException` gerando HTTP 409 Conflict controlado.
3. **Preservação de Integridade do Tracker do EF Core:**
   - A atualização de versão e status do `Quote` é executada de forma atômica no PostgreSQL sob o lock já adquirido (`ExecuteSqlInterpolatedAsync`), evitando exceções de colisão de OCC de rastreamento de entidades geradas por raw queries no EF Core.

---

### 4. REGRAS DE IDEMPOTÊNCIA E ESTADOS DE DOMÍNIO

#### Máquina de Estados:
- **Quote:** `Draft` $\rightarrow$ `Open` $\rightarrow$ `Accepted` $\rightarrow$ **`Converted`** (ou `Expired` / `Cancelled`).
- **SalesOrder:** **`Draft`** $\rightarrow$ **`Converted`** (ou `Cancelled`).
- **Sale:** **`Draft`** $\rightarrow$ **`Completed`** (via `SaleCompletionService`).

#### Comportamento sob Idempotência:
- Se uma requisição repetir a mesma operação (mesma intenção ou retry após timeout HTTP de rede), o sistema detecta o vínculo existente (`SourceQuoteId` no `SalesOrder` ou `SourceOrderId` no `Sale`) e retorna o ID do registro pré-existente com sucesso.
- Se for fornecida uma `Idempotency-Key`, ela é gravada na entidade e respeitada pelo índice único `ux_sales_orders_idempotency_key`.

---

### 5. INTEGRIDADE COMERCIAL — PREÇOS, SNAPSHOTS E CLIENTES

1. **Promoção de Prospect para Cliente:**
   - Se o orçamento foi elaborado para um prospect sem cadastro completo (`CustomerId == null`), a conversão atômica cria automaticamente uma entidade `Customer` real (tipo `individual`), preenchendo o nome a partir de `ProspectNameSnapshot` e associando-a tanto ao `SalesOrder` quanto ao `Quote`.
2. **Preservação Matemática Estrita:**
   - Preços unitários (`UnitPriceSnapshot`), subtotais (`SubtotalAmount`), descontos globais (`GlobalDiscountAmount`) e totais (`TotalAmount`) são copiados com fidelidade decimal (`precision 12, 2/4`).
   - Não ocorre recálculo com valores vigentes da tabela do catálogo, blindando o cliente contra flutuações de preços ocorridas após o aceite da proposta.
3. **Snapshots de Itens:**
   - Nome do produto (`ProductNameSnapshot`), tipo de item (`ItemType`), quantidade e descontos de linha são transferidos integralmente para os `SalesOrderItem` e subsequentemente para os `SaleItem`.

---

### 6. INTEGRAÇÃO COM ESTOQUE, CAIXA E ORDEM DE SERVIÇO

- **Estoque Blindado:** A mera conversão de `Quote` para `SalesOrder` e de `SalesOrder` para `Sale` (status `draft`) **não gera baixa física de estoque** nem registros prematuros no Kardex. A baixa física ocorre única e exclusivamente na chamada a `SaleCompletionService.CompleteSaleAsync` no PDV.
- **Caixa e Recebíveis:** Nenhum título financeiro ou movimento de caixa é antecipado nas etapas de rascunho de pedido ou venda.
- **Ordem de Serviço (OS):**
  - Ao chegar ao PDV e ser finalizada pelo `SaleCompletionService` (homologado no Gate 05-A), a venda gera automaticamente a `OpticalServiceOrder` física no PostgreSQL quando houver armação/lente com receita válida associada.
  - Vendas sem receita permanecem em `pending_prescription`, podendo ser recuperadas posteriormente via `POST /api/sales/{id}/attach-prescription`.

---

### 7. SEGURANÇA ENTERPRISE, RBAC E MULTI-TENANCY

1. **Permissões Canônicas Exigidas:**
   - `POST /api/sales-orders/from-quote`: Exige `[RequirePermission(PermissionKeys.Quotes.Edit)]`.
   - `POST /api/sales-orders/{id}/convert-to-sale`: Exige `[RequirePermission(PermissionKeys.Sales.Create)]`.
2. **Isolamento Multi-Tenant e Multi-Branch (Fail-Closed):**
   - O `tenantId` é extraído exclusivamente do token autenticado (`ICurrentTenant`), impossibilitando acesso cruzado entre óticas distintas.
   - As queries utilizam cláusula obrigatória `tenant_id = {tenantId}`.
   - O `BranchId` é validado contra o documento de origem: se o operador solicitar a conversão informando uma filial divergente do orçamento, a operação é rejeitada com `ValidationException`.

---

### 8. FRONTEND NEXT.JS — EXPERIÊNCIA DO OPERADOR NO BALCÃO

1. **Página de Detalhes do Orçamento (`/comercial/orcamentos/[id]`):**
   - Integrada com `useConvertQuoteToSalesOrder`.
   - Botão "Gerar Pedido" exibe estado de loading (`Loader2`) e é desabilitado (`disabled={isConverting}`) durante a requisição, prevenindo duplo clique no cliente.
   - Tratamento de status HTTP 409 Conflict exibindo toast explicativo ("Orçamento já convertido ou em processamento").
   - Redirecionamento automático e transparente para `/comercial/pedidos/[orderId]`.
2. **Página de Detalhes do Pedido (`/comercial/pedidos/[id]`):**
   - Integrada com `useConvertSalesOrderToSale`.
   - Botão "Enviar ao PDV" com desativação preventiva contra duplo clique.
   - Redirecionamento imediato para a tela de checkout do PDV com a venda rascunho carregada.
3. **Validação de Build e Testes Unitários:**
   - `npm test -- --run` (Vitest): **86/86 PASS**.
   - `npm run build` (Next.js 15.5.28 App Router): **Compiled successfully in 97s** (todas as 359 rotas estáticas e dinâmicas geradas sem erros de tipo).

---

### 9. BATERIA DE TESTES DE INTEGRAÇÃO POSTGRESQL REAL (7/7 PASS)

Classe de Testes: `OticaSaas.Api.Tests.Domain.Sales.QuoteToSaleAtomicConversionIntegrationTests`  
Infraestrutura: PostgreSQL Real (`PostgresTestBase` com schemas e conexões independentes)

```
Execução de teste para OticaSaas.Api.Tests.dll (.NETCoreApp,Version=v10.0)
Aprovado!  – Com falha: 0, Aprovado: 7, Ignorado: 0, Total: 7, Duração: 4 s
```

| Cenário de Teste | Objetivo & Validação Operacional | Status | Comprovação PostgreSQL |
|---|---|:---:|---|
| **Cenário 1** | Conversão atômica Quote $\rightarrow$ SalesOrder com preservação integral de valores e snapshots | **PASS** | `SalesOrder` persistido com status `DRAFT`, valores matematicamente idênticos aos do Quote, eventos auditados gravados em `quote_event_logs` e `sales_order_event_logs`. |
| **Cenário 2** | Concorrência real: 2 operadores convertendo o mesmo Quote simultaneamente (`Task.WhenAll` com 2 DbContexts independentes) | **PASS** | **Exatamente 1 SalesOrder gerado no PostgreSQL**. Ambos os operadores recebem o ID do mesmo pedido com integridade garantida. |
| **Cenário 3** | Retry sequencial / Idempotência da conversão Quote $\rightarrow$ SalesOrder | **PASS** | A segunda chamada retorna o pedido existente sem recriar linhas nem corromper status. |
| **Cenário 4** | Concorrência real: 2 conversões simultâneas do mesmo SalesOrder para Sale (`Task.WhenAll` com 2 DbContexts independentes) | **PASS** | **Exatamente 1 Sale gerado no PostgreSQL**. Status do SalesOrder migrado para `CONVERTED` sem duplicidade. |
| **Cenário 5** | Rejeição estrita de orçamento expirado (`QuoteStatus.Expired`) | **PASS** | Lança `ValidationException`, aborta a transação e marca o status do orçamento como expirado. |
| **Cenário 6** | Conversão de orçamento com cliente prospect (`CustomerId == null`) | **PASS** | Cria automaticamente um novo `Customer` no banco, associa ao pedido e ao orçamento, sem nulos órfãos. |
| **Cenário 7** | Ciclo E2E completo: Quote $\rightarrow$ SalesOrder $\rightarrow$ Sale $\rightarrow$ PDV Completion $\rightarrow$ Optical Service Order | **PASS** | Fluxo comercial completo executado. O `SaleCompletionService` commita a venda, **baixa o estoque exatamente 1x (10 $\rightarrow$ 9)** e gera a **`OpticalServiceOrder` física** associada à receita médica. |

---

### 10. REGRESSÃO GERAL DE HOMOLOGAÇÃO

- **Backend Build (`dotnet build`):** Exit Code 0 (0 erros).
- **Testes Gate 06 (Quote $\rightarrow$ SalesOrder $\rightarrow$ Sale):** **7/7 PASS** (Exit Code 0).
- **Testes Gate 05-A (Sale $\rightarrow$ Optical Service Order):** **8/8 PASS** (Exit Code 0).
- **Frontend Vitest (`npm test -- --run`):** **86/86 PASS** (Exit Code 0).
- **Frontend Build (`npm run build`):** Exit Code 0 (359 páginas compiladas com sucesso no Next.js 15.5.28).

---

### 11. MATRIZ DE RISCOS REMANESCENTES & PENDÊNCIAS HERDADAS

As seguintes pendências estruturais permanecem rastreadas no backlog transversal para os próximos gates:
1. **React 19 / App Router:** Compatibilidade de migração oficial a ser executada em etapa de infraestrutura dedicada antes do piloto real.
2. **Gate 07 (Financeiro $\rightarrow$ Crédito / Crediário):** Conciliação de recebíveis parcelados, juros e limites de crédito no balcão.
3. **Idempotência de Webhook Asaas:** Proteção contra reprocessamento concorrente de notificações de Pix/Boleto.
4. **Kardex / Refações de Laboratório:** Rastreamento de perdas de quebra de lentes em laboratório óptico interno.

---

### 12. VEREDITO TÉCNICO FINAL

**Classificação:** `COMMERCIAL_CONVERSION_CORE_VERIFIED`  
**Status do Gate 06:** **CONCLUÍDO E HOMOLOGADO NO NÚCLEO TRANSACIONAL**

O fluxo comercial Orçamento $\rightarrow$ Pedido de Venda $\rightarrow$ Venda PDV $\rightarrow$ Ordem de Serviço está plenamente protegido contra concorrência, idempotente e integrado de ponta a ponta.
