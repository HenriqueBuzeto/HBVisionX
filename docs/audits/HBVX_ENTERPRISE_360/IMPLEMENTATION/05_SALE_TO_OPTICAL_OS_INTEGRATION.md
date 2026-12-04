# HB VISION X — RELATÓRIO TÉCNICO DE IMPLEMENTAÇÃO E HOMOLOGAÇÃO
## Saneamento Definitivo da Integração Venda → Ordem de Serviço (HBVX-OPS-009) & Idempotência de Checkout (HBVX-OPS-001)

- **Data / Timestamp:** 23 de Outubro de 2026
- **Branch:** `patch/ops-sale-optical-os-integration`
- **Branch Base:** `patch/gate2-nextjs-migration` (Commit base: `7f21d75`)
- **Snapshot Histórico Protegido:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Autoria:** Principal ERP Software Architect · Staff .NET Engineer · PostgreSQL Transaction Specialist · Enterprise QA Lead

---

### 1. SUMÁRIO EXECUTIVO

Em conformidade rigorosa com a deliberação do Gate 2 e diretrizes de liberação para a fase operacional P0, foi concluída com sucesso a eliminação definitiva da **geração fictícia de Ordem de Serviço (OS)** no fluxo de finalização de vendas de balcão e PDV do **HB Vision X**, bem como o saneamento do **contrato de idempotência** de ponta a ponta (`Browser → BFF Proxy → SalesController → SaleCompletionService → PostgreSQL`).

#### Principais Resultados Obtidos:
1. **Persistência Atômica Comprovada (Estratégia A - Transação Local Única):**
   - A criação da `OpticalServiceOrder` física foi incorporada **DENTRO** da transação principal (`NpgsqlTransaction`) de `SaleCompletionService`, antes do commit no banco de dados.
   - Eliminou-se o efeito pós-commit vulnerável `TriggerOSWorkflowAsync` que apenas alterava indicadores em memória/banco sem persistir a ordem real.
   - Qualquer falha de integridade, snapshot ou persistência provoca rollback integral e automático tanto da venda quanto do caixa e do estoque.
2. **Classificação Rigorosa de Produtos pelo Catálogo:**
   - Abandonada terminantemente a heurística incorreta `sale.Items.Any()`.
   - Vendas que envolvem produtos classificados como armações (`frame`), lentes oftálmicas (`lens`, `assembled_glasses`) ou lentes de contato (`contact_lens`) são identificadas por tipagem oficial.
   - Apenas vendas elegíveis com receita médica válida (`CustomerOpticalPrescriptionId`) geram a OS física correspondente com vínculo imutável `os.LinkSale(sale.Id)`.
3. **Tratamento Explícito de Pendências:**
   - Vendas ópticas sem receita associada não geram OS fantasma: recebem status explícito `OpticalDataStatus = "pending_prescription"` e `OpticalServiceRequired = true`.
   - Vendas sem itens ópticos (ex: flanelas, estojos, produtos avulsos de higiene) recebem `OpticalDataStatus = "not_required"` e `OpticalServiceRequired = false`.
4. **Proteção Total contra Dupla Baixa de Estoque e Duplicação Financeira:**
   - A baixa física do estoque é efetuada uma única vez pelo serviço de venda (`DeductStockAsync`).
   - Os itens mapeados para a Ordem de Serviço física recebem a diretriz explícita `requiresStockReservation: false`, assegurando que o Kardex não sofra duplicidade de débito ou retenções espúrias.
5. **Contrato de Idempotência Saneado (HBVX-OPS-001):**
   - O BFF Proxy (`app/api/_proxy/backendFetch.ts`) propaga formalmente o header `Idempotency-Key`.
   - As interfaces do PDV (`PdvWorkspace.tsx` e `useSale.ts`) geram e enviam o cabeçalho padronizado.
   - O `SalesController.cs` prioriza o header `Idempotency-Key`, suporta o body e rejeita requisições sem chave (HTTP 400 Bad Request), impedindo a geração cega de GUIDs aleatórios.
   - Retries com a mesma chave de idempotência retornam o payload da venda já concluída sem duplicar OS, caixa ou estoque.

---

### 2. CAUSA-RAIZ E DIAGNÓSTICO TÉCNICO

#### 2.1. O Defeito Anterior (HBVX-OPS-009)
No método `SaleCompletionService.TriggerOSWorkflowAsync`:
```csharp
// Código defeituoso pré-existente:
private async Task TriggerOSWorkflowAsync(...)
{
    // Modificava apenas os campos da entidade Sale
    sale.OpticalServiceRequired = true;
    sale.OpticalDataStatus = hasPrescription ? "complete" : "pending";
    await _dbContext.SaveChangesAsync();
    // Comentário fictício: "// TODO: Auto-generate OS!"
}
```
Esse fluxo:
- Era disparado **após** `tx.CommitAsync()`, de forma assíncrona desacoplada.
- Não chamava o use-case nem persistia a tabela `optical_service_orders`.
- Enganava o frontend exibindo que a venda possuía dados ópticos completos, sem que nenhuma OS existisse no banco de dados.

#### 2.2. A Falha de Idempotência (HBVX-OPS-001)
No `SalesController.cs`:
```csharp
// Código defeituoso pré-existente:
var idempotencyKey = Request.Headers["Idempotency-Key"].FirstOrDefault()
    ?? Guid.NewGuid().ToString("N"); // Falha grave: gerava GUID novo a cada retry caso o header não viesse
```
E no proxy Next.js BFF (`backendFetch.ts`), o cabeçalho `Idempotency-Key` não constava na lista de headers repassados ao backend .NET, quebrando a garantia de execução única.

---

### 3. ARQUITETURA DA SOLUÇÃO (ESTRATÉGIA A)

Optou-se pela **Estratégia A — Transação Local Única**, garantindo ACID estrito no mesmo banco de dados PostgreSQL:

```
[Cliente / PDV]
       │
       ▼ (POST /api/sales/{id}/complete com Header "Idempotency-Key")
[Next.js BFF (backendFetch.ts)]
       │ (Propagação explícita do Header Idempotency-Key)
       ▼
[SalesController.cs]
       │ (Valida idempotencyKey estável; rejeita se ausente)
       ▼
[SaleCompletionService.cs]
       │
       ├──► Abre NpgsqlTransaction (READ COMMITTED)
       ├──► Verifica Idempotência na tabela 'sale_idempotencies'
       ├──► Realiza DeductStockAsync (Kardex: 1 baixa única)
       ├──► Atualiza Sale (Status = "completed", SaleNumber via sequence)
       ├──► Registra CashMovements e SaleStatusHistory
       ├──► Executa GenerateOpticalServiceOrderInsideTransactionAsync:
       │        ├─ Avalia ProductType dos itens (frame, lens, contact_lens)
       │        ├─ Se não houver itens ópticos: OpticalDataStatus = "not_required"
       │        ├─ Se houver itens ópticos mas sem receita: OpticalDataStatus = "pending_prescription"
       │        └─ Se houver itens ópticos com receita:
       │             ├─ Obtém CustomerOpticalPrescription
       │             ├─ Congela OpticalPrescriptionSnapshot
       │             ├─ Congela ServiceOrderFrame & Measurements
       │             ├─ Gera Número OS via IOpticalServiceOrderNumberGenerator
       │             ├─ Cria OpticalServiceOrder (Status DRAFT, LinkSale)
       │             ├─ Congela CommercialSnapshot
       │             ├─ Mapeia ServiceOrderItems (requiresStockReservation: false)
       │             ├─ Registra ServiceOrderEventLog
       │             └─ Marca OpticalDataStatus = "complete"
       ├──► SaveChangesAsync()
       ├──► tx.CommitAsync()
       └──► Retorna resultado persistido
```

---

### 4. ARQUIVOS MODIFICADOS E DETALHES DE IMPLEMENTAÇÃO

1. **`backend/src/OticaSaas.Api/Services/SaleCompletionService.cs`:**
   - Injeção de `IOpticalServiceOrderNumberGenerator`.
   - Remoção completa do antigo `TriggerOSWorkflowAsync`.
   - Implementação de `GenerateOpticalServiceOrderInsideTransactionAsync` executado antes de `_dbContext.SaveChangesAsync()` e `tx.CommitAsync()`.
   - Respeito estrito aos check constraints do schema PostgreSQL (`status = "completed"` em minúsculo).
2. **`backend/src/OticaSaas.Api/Controllers/SalesController.cs`:**
   - Leitura de `Idempotency-Key` via header HTTP ou payload JSON `request.IdempotencyKey`.
   - Rejeição com HTTP 400 se ambas ausentes.
3. **`app/api/_proxy/backendFetch.ts`:**
   - Extração do header `Idempotency-Key` / `idempotency-key` da requisição do cliente e inclusão garantida nos headers encaminhados ao backend.
4. **`features/pdv/workspace/PdvWorkspace.tsx` & `features/pdv/hooks/useSale.ts`:**
   - Envio explícito do header HTTP `Idempotency-Key` na chamada `/api/sales/${saleId}/complete`.
5. **`backend/tests/OticaSaas.Api.Tests/Domain/Sales/SaleToOpticalServiceOrderIntegrationTests.cs`:**
   - Bateria de testes de integração contra instância real isolada do PostgreSQL (`PostgresTestBase`).

---

### 5. EVIDÊNCIAS DE TESTES E HOMOLOGAÇÃO

#### 5.1. Testes de Integração PostgreSQL do Fluxo Venda → OS
Executados diretamente via `dotnet test` filtrando a suíte `SaleToOpticalServiceOrderIntegrationTests`:
```
Versão do VSTest 18.0.1 (x64)
Iniciando execução de teste...
1 arquivos de teste no total corresponderam ao padrão especificado.

Aprovado!  – Com falha: 0, Aprovado: 4, Ignorado: 0, Total: 4, Duração: 2 s - OticaSaas.Api.Tests.dll (net10.0)
```
**Cenários Comprovados em Banco de Dados Real:**
1. `CompleteAsync_OpticalSaleWithValidPrescription_AtomicallyPersistsOpticalServiceOrder`:
   - Venda de armação Ray-Ban + lente Crizal com receita associada.
   - Resultou em exatamente 1 registro persistido em `optical_service_orders`.
   - Vínculo verificado: `os.SaleId == sale.Id`, `os.CustomerId == customer.Id`.
   - Snapshots imutáveis de prescrição (esférico, cilíndrico, eixo) e armação gravados com sucesso.
   - Verificação de estoque: armação consumida exatamente 1 vez no saldo físico e Kardex.
2. `CompleteAsync_SameIdempotencyKey_IsIdempotentAndDoesNotDuplicateOS`:
   - Múltiplas submissões consecutivas com a mesma `Idempotency-Key`.
   - Não houve duplicação de OS (total de OS mantido em 1) e nenhum movimento de estoque duplicado.
3. `CompleteAsync_OpticalSaleWithoutPrescription_ExplicitlyMarksPendingPrescriptionAndDoesNotCreateFakeOS`:
   - Venda de produto óptico sem receita.
   - Persistência com `OpticalDataStatus = "pending_prescription"` e nenhuma OS fictícia gravada.
4. `CompleteAsync_PureAccessorySale_MarksNotRequiredAndDoesNotCreateOS`:
   - Venda de flanela de microfibra (acessório não-óptico).
   - Persistência com `OpticalDataStatus = "not_required"`, `OpticalServiceRequired = false` e nenhuma OS criada.

#### 5.2. Regressão Integral do Backend .NET
Executada a totalidade dos testes da solução (`OticaSaas.Api.Tests`):
```
Aprovado!  – Com falha: 0, Aprovado: 828, Ignorado: 0, Total: 828, Duração: 11 m 42 s - OticaSaas.Api.Tests.dll (net10.0)
```
- **Total de Testes Aprovados:** 828/828 (100% PASS, acréscimo líquido de 4 novos testes do fluxo Venda → OS).
- **Exit Code:** 0.

#### 5.3. Testes do Frontend (Vitest)
Executados via `npm test -- --run`:
```
Test Files  18 passed (18)
     Tests  86 passed (86)
  Duration  40.14s
```
- **Total de Testes Frontend:** 86/86 (100% PASS).
- **Exit Code:** 0.

#### 5.4. Verificação Transversal do Gate 2 (Next.js & Dependências)
Conforme solicitado na auditoria transversal:
- `next`: **15.5.28**
- `react`: **18.3.1**
- `react-dom`: **18.3.1**
- `@types/react`: **18.3.28**
- `sharp`: **0.35.5** (transitivamente provido sob Next.js)
- A árvore do `npm ls` demonstra perfeita consistência e ausência de colisões de tipos nos arquivos modificados da integração.

---

### 6. STATUS FINAL DA ETAPA

| Requisito / Critério | Situação | Parecer |
| :--- | :---: | :--- |
| Eliminação de OS fictícia | Concluído | Nenhuma OS é criada sem validação e persistência real |
| Persistência atômica da OS | Concluído | Integrado na transação principal do PostgreSQL |
| Proteção de estoque/Kardex | Concluído | Dedução única na venda; sem duplicação pela OS |
| Idempotência de Checkout | Concluído | Header repassado por UI/BFF e validado no backend |
| Testes PostgreSQL específicos | 4/4 PASS | Homologação em banco isolado validada |
| Regressão Backend (.NET) | 828/828 PASS | Sem efeitos colaterais nos demais módulos |
| Regressão Frontend (Vitest) | 86/86 PASS | Sem regressões |
| Status Geral | **VERIFIED** | Fluxo Venda → OS saneado e homologado |
