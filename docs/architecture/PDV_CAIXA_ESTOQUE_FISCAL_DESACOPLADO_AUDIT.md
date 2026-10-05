# PDV_CAIXA_ESTOQUE_FISCAL_DESACOPLADO_AUDIT.md

**Created:** 2026-06-02  
**Type:** Audit Report  
**Status:** IN PROGRESS  

---

## 1. Backend Audit

### 1.1 SalesController.cs

**Location:** `backend/src/OticaSaas.Api/Controllers/SalesController.cs`

**Endpoints:**
- `GET /sales/{id}` - Buscar venda por ID
- `GET /sales` - Listar vendas com filtros (status, branchId, customerId, startDate, endDate)
- `POST /sales/draft` - Criar rascunho de venda
- `GET /sales/{id}/items` - Listar itens da venda
- `POST /sales/{id}/items` - Adicionar item à venda
- `POST /sales/{id}/payments` - Adicionar pagamento à venda
- `POST /sales/{id}/complete` - Finalizar venda

**Status:** ✅ Funcional

**Observações:**
- Usa CQRS (IQueryDispatcher, ICommandDispatcher)
- Usa AppDbContext para acesso direto ao banco
- Não usa SaleService diretamente (usa Commands/Queries)
- Endpoint de finalização de venda existe

---

### 1.2 SaleService.cs

**Location:** `backend/src/OticaSaas.Api/Services/SaleService.cs`

**Métodos:**
- `CreateDraftAsync` - Cria rascunho de venda
- `AddItemAsync` - Adiciona item à venda
- `AddPaymentAsync` - Adiciona pagamento à venda
- `ResetPaymentsAsync` - Remove todos os pagamentos
- `CompleteAsync` - Finaliza venda
- `CancelAsync` - Cancela venda

**Status:** ✅ Funcional

**Observações:**
- Orquestra serviços especializados:
  - SaleDraftService
  - SalePaymentService
  - SaleCancellationService
  - SaleCompletionService
- Boa separação de responsabilidades

---

### 1.3 SaleCompletionService.cs

**Location:** `backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`

**Fluxo de finalização de venda:**

1. **Validações:**
   - ✅ IdempotencyKey obrigatório
   - ✅ Lock na tabela de vendas para evitar dupla finalização
   - ✅ Valida status da venda (apenas draft pode ser finalizada)
   - ✅ Valida caixa vinculado
   - ✅ Valida caixa aberto
   - ✅ Valida caixa da mesma filial
   - ✅ Valida itens existentes
   - ✅ Valida pagamentos >= total da venda

2. **Revalidação de descontos:**
   - ✅ Revalida regras de desconto antes de finalizar
   - ✅ Bloqueia finalização se regra não for mais válida
   - ✅ Bloqueia finalização se regra mudou

3. **Baixa de estoque:**
   - ✅ DeductStockAsync - baixa estoque com lock
   - ✅ Valida estoque disponível
   - ✅ Atualiza StockBalance
   - ✅ Cria StockMovement
   - ✅ Usa FOR UPDATE para lock

4. **Movimentos de caixa:**
   - ✅ CreateCashMovements - cria movimentos para cada pagamento
   - ✅ Vincula ao CashSession

5. **Atualização da venda:**
   - ✅ Muda status para "completed"
   - ✅ Define SoldAt
   - ✅ Gera número de venda (saleNumber)
   - ✅ Cria SaleStatusHistory

6. **Idempotência:**
   - ✅ Usa SaleIdempotency para evitar duplicidade
   - ✅ Trata violação de unique constraint

7. **Comissão:**
   - ✅ TriggerCommissionAsync - cria comissão se SellerProfileId existir

8. **CRM:**
   - ✅ TriggerCrmEventAsync - dispara evento de CRM
   - ✅ Não falha a venda se CRM falhar

9. **Audit Log:**
   - ✅ LogAsync - registra auditoria

**Status:** ✅ Funcional

**Observações:**
- Fluxo transacional bem implementado
- Idempotência bem implementada
- Lock para evitar dupla finalização
- Validações robustas
- **FALTA:** Não cria documento fiscal interno
- **FALTA:** Não valida se fiscal está configurado
- **FALTA:** Não cria fiscal_job

---

### 1.4 SaleDraftService.cs

**Location:** `backend/src/OticaSaas.Api/Services/SaleDraftService.cs`

**Fluxo de criação de rascunho:**

1. **Validações:**
   - ✅ BranchId obrigatório
   - ✅ CashSessionId obrigatório
   - ✅ Valida caixa existe
   - ✅ Valida caixa aberto
   - ✅ Valida caixa da mesma filial

2. **Criação:**
   - ✅ Gera saleNumber via função PostgreSQL
   - ✅ Cria Sale com status "draft"
   - ✅ Cria SaleStatusHistory

3. **Adição de item:**
   - ✅ Valida ProductId
   - ✅ Valida quantidade > 0
   - ✅ Valida preço >= 0
   - ✅ Valida venda existe
   - ✅ Valida venda em draft
   - ✅ Valida produto existe
   - ✅ Cria SaleItem
   - ✅ Atualiza subtotal e total da venda
   - ✅ Audit log

**Status:** ✅ Funcional

**Observações:**
- Validações robustas
- Audit log bem implementado
- **FALTA:** Não valida estoque disponível ao adicionar item
- **FALTA:** Não reserva estoque ao adicionar item

---

### 1.5 SalePaymentService.cs

**Location:** `backend/src/OticaSaas.Api/Services/SalePaymentService.cs`

**Fluxo de adição de pagamento:**

1. **Validações:**
   - ✅ Valida valor > 0
   - ✅ Valida venda existe
   - ✅ Valida venda em draft
   - ✅ Valida caixa vinculado

2. **Normalização de método:**
   - ✅ Normaliza método de pagamento
   - ✅ Mapeia para métodos padrão

3. **Criação:**
   - ✅ Cria SalePayment
   - ✅ Audit log

4. **Reset:**
   - ✅ ResetPaymentsAsync - remove todos os pagamentos

**Status:** ✅ Funcional

**Observações:**
- Validações básicas
- Normalização de métodos bem implementada
- **FALTA:** Não valida se pagamento + troco está correto
- **FALTA:** Não valida limite de pagamento por método

---

### 1.6 FinanceCashSessionsController.cs

**Location:** `backend/src/OticaSaas.Api/Controllers/FinanceCashSessionsController.cs`

**Endpoints:**
- `GET /finance/cash-sessions` - Listar sessões de caixa
- `GET /finance/cash-sessions/current` - Buscar sessão atual do usuário
- `GET /finance/cash-sessions/{id}` - Buscar sessão por ID
- `POST /finance/cash-sessions` - Abrir caixa
- `PUT /finance/cash-sessions/{id}/close` - Fechar caixa

**Status:** ✅ Funcional

**Observações:**
- Usa AppDbContext diretamente (não CQRS)
- Valida caixa aberto ao buscar atual
- Valida status ao fechar caixa
- **FALTA:** Não valida se há vendas em andamento ao fechar caixa
- **FALTA:** Não calcula diferença entre esperado e informado

---

### 1.7 StockController.cs

**Location:** `backend/src/OticaSaas.Api/Controllers/StockController.cs`

**Endpoints:**
- `GET /api/stock/balances` - Listar saldos de estoque
- `GET /api/stock/movements` - Listar movimentos de estoque
- `POST /api/stock/adjustments` - Criar ajuste de estoque

**Status:** ✅ Funcional

**Observações:**
- Usa CQRS (IQueryDispatcher, ICommandDispatcher)
- **FALTA:** Não há endpoint para baixa manual de estoque
- **FALTA:** Não há endpoint para reserva de estoque

---

### 1.8 FiscalDocumentsController.cs

**Location:** `backend/src/OticaSaas.Api/Controllers/FiscalDocumentsController.cs`

**Endpoints:**
- `GET /fiscal/documents` - Listar documentos fiscais
- `GET /fiscal/documents/{id}` - Buscar documento fiscal por ID

**Status:** ⚠️ Parcial

**Observações:**
- Apenas endpoints de leitura
- **FALTA:** Não há endpoint para criar documento fiscal
- **FALTA:** Não há endpoint para vincular documento fiscal à venda
- **FALTA:** Não há endpoint para criar documento fiscal pendente

---

## 2. Frontend Audit

### 2.1 PDV

**Location:** `app/(app)/pdv/`

**Arquivos:**
- `page.tsx` - Redireciona para `/pdv/balcao`
- `balcao/page.tsx` - Importa `@/features/pdv/cash/PDVPage`
- `nfce/page.tsx` - (não auditado)

**Status:** ❌ Quebrado

**Problemas:**
- `balcao/page.tsx` importa `@/features/pdv/cash/PDVPage` mas esse caminho não existe
- Diretório `features/` não existe
- Componente PDVPage não encontrado
- PDV não funcional

**Ação necessária:**
- Criar componente PDVPage ou corrigir o caminho de importação

---

### 2.2 Caixa PDV

**Location:** `app/(pdv)/pdv/caixa/page.tsx`

**Status:** ❌ Placeholder

**Problemas:**
- Apenas um placeholder simples sem implementação
- Não chama API de caixa
- Não implementa abertura/fechamento de caixa
- Não implementa sangria/suprimento
- Não implementa movimentações

**Ação necessária:**
- Implementar tela de caixa do PDV com chamadas à API

---

### 2.3 Caixa Financeiro

**Location:** `app/(app)/financeiro/caixa/page.tsx`

**Status:** ✅ Funcional

**Observações:**
- Arquivo grande (1206 linhas)
- Implementa listagem de sessões de caixa
- Implementa listagem de movimentos
- Implementa abertura/fechamento de caixa
- Implementa sangria/suprimento
- Chama API `/finance/cash-sessions`
- **FALTA:** Não integrado com PDV
- **FALTA:** Não valida se há vendas em andamento ao fechar caixa

---

## 3. Fluxo Atual Identificado

### 3.1 Criação de Venda

**Backend:** ✅ Implementado  
**Frontend:** ❌ Não implementado

**Endpoints backend:**
- `POST /sales/draft` - Criar rascunho
- `POST /sales/{id}/items` - Adicionar item
- `POST /sales/{id}/payments` - Adicionar pagamento
- `POST /sales/{id}/complete` - Finalizar venda

**Validações backend:**
- ✅ Caixa aberto
- ✅ Caixa da mesma filial
- ✅ Itens existentes
- ✅ Pagamento >= total
- ✅ Estoque disponível
- ✅ Idempotência

**FALTA:**
- ❌ Frontend PDV não funcional
- ❌ Frontend não valida caixa aberto
- ❌ Frontend não valida estoque

---

### 3.2 Baixa de Estoque

**Backend:** ✅ Implementado em SaleCompletionService.DeductStockAsync  
**Frontend:** ❌ Não implementado

**Validações backend:**
- ✅ Lock no StockBalance (FOR UPDATE)
- ✅ Valida estoque disponível
- ✅ Atualiza PhysicalQty
- ✅ Cria StockMovement
- ✅ Vincula à venda

**FALTA:**
- ❌ Não há constraint única para evitar baixa duplicada
- ❌ Não há índice único em (tenant_id + sale_id + sale_item_id + movement_type)

---

### 3.3 Movimentos de Caixa

**Backend:** ✅ Implementado em SaleCompletionService.CreateCashMovements  
**Frontend:** ❌ Não integrado com PDV

**Validações backend:**
- ✅ Cria CashMovement para cada pagamento
- ✅ Vincula ao CashSession
- ✅ Calcula troco

**FALTA:**
- ❌ Não valida se CashSession existe
- ❌ Não valida se CashSession está aberto
- ❌ Não cria movimento de sangria/suprimento

---

### 3.4 Fiscal

**Backend:** ⚠️ Parcial  
**Frontend:** ❌ Não implementado

**Status atual:**
- ❌ SaleCompletionService NÃO cria FiscalDocument
- ❌ SaleCompletionService NÃO cria FiscalJob
- ❌ Não há endpoint para criar documento fiscal pendente
- ❌ Não há validação de configuração fiscal
- ❌ Não há feature flag fiscal

**FALTA:**
- ❌ Criar FiscalDocument com status PendingFiscal ao finalizar venda
- ❌ Não transmitir para SEFAZ
- ❌ Não criar FiscalJob se FiscalEnabled = false

---

## 4. Problemas Identificados

### 4.1 Backend

1. **SaleCompletionService não cria documento fiscal**
   - Ao finalizar venda, não cria FiscalDocument
   - Não cria FiscalJob
   - Fiscal não está desacoplado

2. **Falta constraint única para baixa de estoque**
   - Risco de baixa duplicada
   - Precisa criar índice único em (tenant_id + sale_id + sale_item_id + movement_type)

3. **FinanceCashSessionsController não valida vendas em andamento**
   - Ao fechar caixa, não valida se há vendas em draft
   - Pode fechar caixa com vendas pendentes

4. **FiscalDocumentsController não tem endpoint de criação**
   - Apenas leitura
   - Precisa criar endpoint para criar documento fiscal pendente

5. **Falta feature flag fiscal**
   - Não há configuração FiscalEnabled
   - Não há configuração FiscalProvider
   - Não há configuração FiscalMode

---

### 4.2 Frontend

1. **PDV não funcional**
   - Componente PDVPage não encontrado
   - Caminho de importação incorreto
   - PDV completamente quebrado

2. **Caixa PDV não implementado**
   - Apenas placeholder
   - Não chama API
   - Não implementa funcionalidades

3. **Falta validação de caixa aberto no frontend**
   - PDV não valida se caixa está aberto
   - Não impede venda sem caixa

4. **Falta validação de estoque no frontend**
   - PDV não valida estoque disponível
   - Não impede venda com estoque insuficiente

5. **Falta validação de pagamento no frontend**
   - PDV não valida pagamento >= total
   - Não impede finalização com pagamento incompleto

---

## 5. Riscos

### 5.1 Alto Risco

1. **Baixa de estoque duplicada**
   - Risco: Inconsistência de estoque
   - Causa: Falta de constraint única
   - Mitigação: Criar índice único

2. **PDV não funcional**
   - Risco: Sistema não pode operar
   - Causa: Componente PDVPage não encontrado
   - Mitigação: Criar ou corrigir componente PDV

3. **Fiscal não desacoplado**
   - Risco: Vendas ficam sem documento fiscal
   - Causa: SaleCompletionService não cria FiscalDocument
   - Mitigação: Implementar criação de FiscalDocument pendente

---

### 5.2 Médio Risco

1. **Fechamento de caixa com vendas em andamento**
   - Risco: Caixa fechado com vendas pendentes
   - Causa: Falta de validação
   - Mitigação: Adicionar validação

2. **Falta validações no frontend**
   - Risco: Usuário pode finalizar venda inválida
   - Causa: Falta de validação no frontend
   - Mitigação: Adicionar validações

---

## 6. Recomendações

### 6.1 Backend (Prioridade Alta)

1. **Criar FiscalDocument ao finalizar venda**
   - Adicionar em SaleCompletionService.CompleteAsync
   - Criar FiscalDocument com status PendingFiscal
   - Não transmitir para SEFAZ
   - Vincular à venda

2. **Adicionar constraint única para baixa de estoque**
   - Criar migration para índice único
   - Índice em (tenant_id + sale_id + sale_item_id + movement_type)

3. **Adicionar validação de vendas em andamento ao fechar caixa**
   - Validar se há vendas em draft
   - Bloquear fechamento se houver

4. **Criar endpoint para criar documento fiscal pendente**
   - POST /fiscal/documents
   - Criar FiscalDocument com status PendingFiscal

5. **Adicionar feature flag fiscal**
   - Criar configuração FiscalEnabled
   - Criar configuração FiscalProvider
   - Criar configuração FiscalMode

---

### 6.2 Frontend (Prioridade Alta)

1. **Corrigir PDV**
   - Criar componente PDVPage ou corrigir caminho
   - Implementar fluxo completo de venda
   - Adicionar validações

2. **Implementar tela de caixa do PDV**
   - Chamar API `/finance/cash-sessions/current`
   - Implementar abertura/fechamento
   - Implementar sangria/suprimento

3. **Adicionar validações no PDV**
   - Validar caixa aberto
   - Validar estoque disponível
   - Validar pagamento >= total

---

## 7. Próximos Passos

1. ✅ **Fase 1:** Auditoria do fluxo atual (COMPLETADA)
2. ⏳ **Fase 2:** Modelo de status da venda
3. ⏳ **Fase 3:** Caixa - Abertura, movimentos, fechamento
4. ⏳ **Fase 4:** PDV/Venda - Criar, adicionar item, remover, alterar, pagamento, finalizar
5. ⏳ **Fase 5:** Estoque - Baixa segura e idempotente
6. ⏳ **Fase 6:** Fiscal desacoplado - Documento fiscal interno
7. ⏳ **Fase 7:** Feature flag fiscal
8. ⏳ **Fase 8:** Frontend PDV
9. ⏳ **Fase 9:** Frontend Caixa
10. ⏳ **Fase 10:** Testes obrigatórios
11. ⏳ **Fase 11:** Documentação
12. ⏳ **Fase 12:** Validação final e relatório
