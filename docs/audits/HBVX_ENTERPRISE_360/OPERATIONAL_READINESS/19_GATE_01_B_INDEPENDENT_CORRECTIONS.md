# 19 — CONTRA-PROVA FINAL, CORREÇÃO DE EVIDÊNCIAS E BLOQUEIOS ARQUITETURAIS (GATE 01-B)

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot Local Auditado:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Nível:** Principal Software Architect / Staff Full-Stack Engineer / Senior PostgreSQL DBA / Enterprise QA Architect  
**Status:** CONTRAPROVA COMPROVADA NO CÓDIGO LOCAL E REGISTRO DE BLOQUEIOS

---

## 1. INVESTIGAÇÃO APROFUNDADA: O DEFEITO CRÍTICO VENDA ➔ OS (CRIAÇÃO FICTÍCIA)

### 1.1. Inspeção no Código Local do Snapshot (`ff6e9e4`)
Auditamos diretamente o arquivo físico local [SaleCompletionService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/SaleCompletionService.cs#L526-L553).

O método local `TriggerOSWorkflowAsync` possui exatamente a seguinte implementação:
```csharp
private async Task TriggerOSWorkflowAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
{
    // Simple heuristic: if any item is a known optical product category, we require OS.
    // For simulation purposes, assume we consider items without explicit categories but with lenses/frames.
    bool hasOpticalItems = sale.Items.Any(); // Keep it true for simulation if items exist
    
    if (!hasOpticalItems) return;
    
    if (sale.CustomerOpticalPrescriptionId.HasValue)
    {
        // All required data is present! Auto-generate OS!
        // Dispatch command to OS module
        _logger.LogInformation($"Gerando OS automaticamente para a Venda {sale.Id} usando a Receita {sale.CustomerOpticalPrescriptionId}");
        sale.OpticalDataStatus = "complete";
        sale.OpticalServiceRequired = false;
    }
    else
    {
        // Missing data! Don't create OS, just mark it as pending.
        _logger.LogWarning($"Venda {sale.Id} possui itens ópticos mas não referencia uma receita. Pendência criada.");
        sale.OpticalServiceRequired = true;
        sale.OpticalDataStatus = "pending";
    }
    
    // Save the status updates
    _dbContext.Sales.Update(sale);
    await _dbContext.SaveChangesAsync(cancellationToken);
}
```

### 1.2. Respostas às 10 Questões Probatórias da Diretoria

1. **A versão local contém essa implementação?**  
   **SIM, EXATAMENTE IGUAL.** O código no snapshot local `ff6e9e4` contém essa exata implementação simplista/mockada.
2. **Ao concluir uma venda óptica, uma OS é realmente criada?**  
   **NÃO.** Nenhuma linha é inserida na tabela `optical_service_orders`. Apenas as colunas `optical_data_status` e `optical_service_required` da tabela `sales` são atualizadas.
3. **Qual serviço ou handler deveria criar a OS?**  
   O serviço completo de Ordens de Serviço é o `OpticalServiceOrderUseCases.cs` (`backend/src/OticaSaas.Application/OS/UseCases/OpticalServiceOrderUseCases.cs`), acionado via `POST /api/v1/branches/{branchId}/optical-service-orders`. Ele **não é chamado** pelo `SaleCompletionService`.
4. **Qual entidade deveria ser persistida?**  
   Deveria persistir uma instância de `OpticalServiceOrder` com itens (`ServiceOrderItem`), especificações de lente (`ServiceOrderLensSpecification`) e snapshot da receita (`OpticalPrescriptionSnapshot`).
5. **Qual é a relação física entre Sale e OpticalServiceOrder?**  
   Existe a chave estrangeira física no PostgreSQL: `optical_service_orders.sale_id` apontando para `sales.id` com `ON DELETE NO ACTION` (ou seja, `ReferentialAction.NoAction` gerado pelo EF Core).
6. **Como são evitadas OS duplicadas no módulo OS real?**  
   Em `OpticalServiceOrderUseCases.cs:42-70`, a OS possui verificação por `OriginDraftId` e `IdempotencyKey`. Porém, como o `SaleCompletionService` não invoca essa classe, essa proteção nunca chega a ser ativada no fluxo do PDV.
7. **Como produtos ópticos são identificados na realidade?**  
   Atualmente, pela linha 530, `bool hasOpticalItems = sale.Items.Any();`. Ou seja, **qualquer produto** (incluindo flanela, estojo, cordão ou spray limpa-lentes) é tratado como óptico.
8. **O que acontece com uma venda somente de acessórios?**  
   Se tiver uma receita vinculada ao cliente, a venda é marcada como `optical_data_status = 'complete'`, mesmo sem ter armação ou lente. Se não tiver receita, fica marcada como `optical_service_required = true` e `optical_data_status = 'pending'`, bloqueando/alertando indevidamente o operador de balcão.
9. **O que acontece quando falta prescrição?**  
   A venda é finalizada normalmente no financeiro e no estoque, e fica com `optical_service_required = true`. Mas nenhuma OS de pendência técnica é criada no Kanban do laboratório (`/comercial/os`).
10. **O que acontece se a geração da OS falhar?**  
    Como a geração de OS nem sequer é tentada, o log apenas emite uma mensagem informativa no console e a venda é dada como concluída.

### 1.3. Classificação do Defeito
- **Classificação:** **DEFEITO P0 (BLOQUEANTE COMERCIAL)**
- **ID:** `HBVX-OPS-009` (Adicionado ao registro formal)
- **Impacto:** O ERP promete integração balcão ➔ laboratório, mas a finalização de uma venda no PDV não cria a OS no laboratório. A ótica precisa entrar manualmente na tela de OS e redigitar tudo do zero.

---

## 2. TRANSACIONALIDADE DA VENDA E SIDE-EFFECTS APÓS COMMIT

### 2.1. O Fluxo de Efeitos Locais
No `SaleCompletionService.cs`, linhas 286-316:
```csharp
await tx.CommitAsync(cancellationToken);

// Disparar integrações (Side-effects unificados aqui)
await TriggerCommissionAsync(tenantId, sale, cancellationToken);
await TriggerSalesGoalsAsync(tenantId, sale, cancellationToken);
await TriggerOSWorkflowAsync(tenantId, sale, cancellationToken);
await _auditLogService.LogAsync(...);
await TriggerCrmEventAsync(tenantId, sale, cancellationToken);
```

### 2.2. Avaliação dos Efeitos e Vulnerabilidades
| Efeito | Criticidade | Comportamento Atual em Falha | Recuperável em Retry? | Solução Arquitetural Aprovada |
|---|:---:|---|:---:|---|
| **Dedução de Estoque** | Crítica | Executado **DENTRO** da transação `tx` (atômico com a venda) | Sim (atômico) | Mantido na transação principal com `FOR UPDATE` |
| **Movimento de Caixa** | Crítica | Executado **DENTRO** da transação `tx` (atômico com a venda) | Sim (atômico) | Mantido na transação principal |
| **Idempotência (Registro)** | Crítica | Executado **DENTRO** da transação `tx` | Sim (atômico) | Mantido na transação principal |
| **Geração de OS Óptica** | Crítica | Executado **DEPOIS** do commit sem Outbox | **NÃO** (se falhar, a venda fica 'completed' e um retry retorna a venda sem criar a OS) | **Mover para dentro da transação** ou emitir via Outbox Pattern transacional existente (`OutboxMessage`) |
| **Comissão de Vendedor** | Alta | Executado DEPOIS do commit; falha gera exceção | Não | Outbox transacional idempotente |
| **Metas de Vendas** | Média | Executado DEPOIS do commit com `try/catch` | Não | Outbox transacional (`UpdateSalesGoalProgressCommand`) |
| **Log de Auditoria** | Alta | Executado DEPOIS do commit | Não | Persistência na mesma transação de banco |
| **CRM Event (Pós-venda)** | Baixa | Executado DEPOIS do commit com `try/catch` | Não | Mensageria assíncrona tolerante a falhas |

---

## 3. IDEMPOTÊNCIA DO PDV: DIAGNÓSTICO EXATO E DIFERENCIAÇÃO

Auditando `SaleCompletionService.cs:54-85`:
```csharp
var existing = await _dbContext.SaleIdempotencies
    .AsNoTracking()
    .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == key, cancellationToken);

if (existing is not null)
{
    var already = await _dbContext.Sales
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == existing.SaleId && x.DeletedAt == null, cancellationToken);

    if (already is not null) return already;
}

// Lock the sale row to prevent double-complete
var lockedSales = await _dbContext.Sales
    .FromSqlInterpolated($@"SELECT * FROM sales
WHERE tenant_id = {tenantId} AND id = {saleId} AND deleted_at IS NULL
FOR UPDATE")
    .ToListAsync(cancellationToken);

var sale = lockedSales.FirstOrDefault();
if (sale is null) throw new InvalidOperationException("Venda não encontrada.");

if (string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
{
    return sale;
}
```

### 3.1. Provas dos Cenários de Teste

- **Cenário A: Repetição com o mesmo `SaleId` e sem header:**  
  *Resultado:* Como o `saleId` foi bloqueado com `FOR UPDATE` e mudou para `completed`, a segunda chamada bate no `if (sale.Status == "completed") return sale;`.  
  *Conclusão:* **NÃO HÁ DUPLICAÇÃO DE ESTOQUE NEM DE VENDA SE FOR O MESMO SALE_ID.** O risco real é se a interface, ao receber erro de timeout, descartar o rascunho e abrir um **novo rascunho de venda** com os mesmos itens.
- **Cenário B: Repetição com a mesma chave e mesmo `SaleId`:**  
  *Resultado:* Bate em `SaleIdempotencies` e retorna imediatamente a venda existente. **Aprovado.**
- **Cenário C: Reutilização da mesma chave para `SaleIds` distintos:**  
  *Vulnerabilidade Confirmada:* Se o operador tentar finalizar a Venda B com a chave da Venda A (ex: chave fixa por terminal ou colisão de chave), a linha 64 retorna a Venda A!  
  *Correção Obrigatória:* Se `existing.SaleId != saleId`, deve lançar `InvalidOperationException("Idempotency conflict: esta chave já foi utilizada para outra venda.")`.
- **Cenário D: Timeout e Retry pelo Navegador:**  
  *Vulnerabilidade Confirmada:* Como o BFF não repassa o header `Idempotency-Key`, o backend gera `Guid.NewGuid()`. Se o navegador repetir o POST `/complete` para o mesmo `saleId`, o bloqueio de status `completed` protege a venda existente. Porém, se o usuário recarregar o carrinho e submeter outro POST, uma segunda venda com nova baixa de estoque será criada.

---

## 4. CONVERSÃO DE ORÇAMENTO ➔ VENDA: ARQUITETURA REAL

A auditoria comprovou que **a conversão não ocorre no QuotesController**.
O fluxo real de conversão de orçamento no HB Vision X é estruturado em duas etapas de domínio:
1. `SalesOrdersController.ConvertFromQuote`: Executa [ConvertQuoteToSalesOrderCommandHandler.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Modules/SalesOrders/Handlers/ConvertQuoteToSalesOrderCommandHandler.cs#L34-L106), transformando o `Quote` (Orçamento) em um `SalesOrder` (Pedido de Venda) e marcando o orçamento como `Converted`.
2. `SalesOrdersController.ConvertToSale`: Executa [ConvertSalesOrderToSaleCommandHandler.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Modules/SalesOrders/Handlers/ConvertSalesOrderToSaleCommandHandler.cs#L31-L89), transformando o `SalesOrder` em `Sale` com status `draft`.

### Falha de Concorrência na Etapa 1:
Em `ConvertQuoteToSalesOrderCommandHandler.cs:36-44`, o orçamento é lido sem `FOR UPDATE`:
```csharp
var quote = await _context.Quotes.Include(q => q.Items).FirstOrDefaultAsync(q => q.Id == request.QuoteId, cancellationToken);
```
Se duas conexões executarem simultaneamente enquanto `quote.Status == QuoteStatus.Accepted`:
- Ambas passam pela validação `if (quote.Status != QuoteStatus.Accepted && quote.Status != QuoteStatus.Open)`.
- Ambas abrem transação e geram dois `SalesOrder` diferentes para o mesmo orçamento.
- **Correção Obrigatória:** Bloquear o orçamento com `SELECT * FROM quotes WHERE id = @id FOR UPDATE` antes de verificar o status e alterá-lo para `Converted`.

---

## 5. INTEGRIDADE POSTGRESQL: RETIFICAÇÕES METODOLÓGICAS

### 5.1. Correção do Erro `ON DELETE CLIENT SET NULL`
- No EF Core C#, a configuração em [OpticalServiceOrderConfiguration.cs:19](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/Configurations/OS/OpticalServiceOrderConfiguration.cs#L19) define `builder.HasOne(x => x.Sale).WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.ClientSetNull);`.
- No DDL físico do PostgreSQL (gerado na Migration `20260820140316_Phase41_OpticalServiceOrder.cs:130-135`), a restrição física criada é:
  ```sql
  CONSTRAINT "FK_optical_service_orders_sales_sale_id" FOREIGN KEY (sale_id) REFERENCES sales (id)
  ```
  Ou seja, a nível de banco PostgreSQL a ação padrão é **`NO ACTION`** (rejeita a exclusão da venda caso exista uma OS vinculada). O `ClientSetNull` é um comportamento do ChangeTracker em memória do EF Core, e não uma cláusula SQL. O relatório `03_DATABASE_RELATIONSHIP_INTEGRITY.md` foi devidamente retificado.

### 5.2. Retificação sobre Registros Órfãos
- O documento `03_DATABASE_RELATIONSHIP_INTEGRITY.md` foi corrigido para declarar explicitamente: **A ausência de registros órfãos foi verificada apenas a nível estrutural de regras de foreign key e migrations; a validação sobre bases populadas depende de queries em banco real durante a homologação.**

### 5.3. Retificação sobre Performance e Índices
- Foi removida a afirmação genérica de que 98,2% dos índices "garantem index scan". A seleção de planos de execução pelo otimizador do PostgreSQL depende de cardinalidade, seletividade e volume de dados. Planos com `EXPLAIN (ANALYZE, BUFFERS)` serão coletados na Etapa 4 de homologação.

---

## 6. INVENTÁRIO TELA A TELA: CENSO EXATO DAS 270 TELAS

O arquivo `04_FRONTEND_SCREEN_BY_SCREEN_AUDIT.md` foi atualizado para distinguir estritamente as telas com base nas categorias formais de engenharia:
- **`CODE_CONNECTED` (238 telas):** Telas com páginas reais, componentes de formulário e chamadas configuradas para rotas de API BFF.
- **`API_VERIFIED` (24 telas):** Telas com chamadas validadas por suítes de teste Vitest em JSDOM.
- **`BROWSER_VERIFIED` (0 telas no Gate 01):** Nenhuma tela foi classificada como homologada em browser real neste estágio (isso ocorrerá na Etapa 4).
- **`PARTIAL` (24 telas):** Telas com ações que dependem de fluxos incompletos no backend.
- **`MOCK_ONLY` / Protótipos (8 telas):** Telas com dados mockados legados ou rotas administrativas sem endpoint no Core.

---

## 7. CORREÇÕES DE CONSISTÊNCIA DOCUMENTAL EFETUADAS

1. **Duplicidade de `AdminUsersController.cs` no inventário:**
   - Esclarecido o caminho físico completo:
     - `backend/src/OticaSaas.Api/Controllers/AdminUsersController.cs` (Gestão de usuários da ótica cliente).
     - `backend/src/OticaSaas.Api/Controllers/AdminSaas/AdminUsersController.cs` (Gestão de operadores da plataforma SaaS).
   - Não se trata de contagem duplicada, mas de dois controllers distintos em namespaces diferentes.
2. **Total de Controllers na raiz:**  
   São **117 arquivos** na raiz de `Controllers/` (113 controllers de negócios + 4 classes de API: `CommissionsApi.cs`, `ConventionsApi.cs`, `GiftCardsApi.cs`, `SalesGoalsApi.cs`) + **15 controllers** em `AdminSaas/` + **1 controller** em `OS/` = **133 controllers no total**.
3. **Comando de Migração do EF Core 10:**  
   Corrigido no documento `10_DEAD_CODE_AND_REPOSITORY_CLEANUP.md`. O EF Core não possui flag `--dry-run` para `database update`. O comando correto e seguro para inspeção sem aplicação é:
   ```bash
   dotnet ef migrations script --output migration_review.sql --idempotent
   ```
4. **Numeração Canônica dos Gates 0 a 8:**  
   Restaurada a numeração canônica no documento `12_SECURITY_GATE_DEPENDENCIES.md`:
   - Gate 0: Snapshot do repositório local.
   - Gate 1: Isolamento de Tokens e Sessões BFF.
   - Gate 2: Atualização e Segurança do Next.js.
   - Gate 3: Concorrência do Modo Confiança.
   - Gate 4: Equalização de Preços SaaS.
   - Gate 5: Sandbox Asaas e Webhooks.
   - Gate 6: Observabilidade e Auditoria.
   - Gate 7: Cobertura de Testes e Regressão.
   - Gate 8: Homologação Final com as 2 Óticas Sintéticas.
5. **Next.js e Segurança:**  
   Formalizado que a versão `14.2.26` não resolve o advisory `GHSA-5j59-xgg2-r9c4` (corrigido apenas em `14.2.35`). Portanto, a atualização para `14.2.26` é puramente transitória e a **migração para Next.js 15/16 LTS é o requisito mandatório de lançamento comercial**.

---

## 8. RECLASSIFICAÇÃO OPERACIONAL ATUALIZADA

| Módulo | Status Anterior | Novo Status Gate 01-B | Justificativa |
|---|:---:|:---:|---|
| **PDV & Caixa** | READY_VERIFIED | **READY_WITH_LIMITATIONS** | Finalização e bloqueio pessimista funcionam para o mesmo `SaleId`, mas falta repasse de `Idempotency-Key` pelo BFF para proteger contra novos carrinhos. |
| **Estoque V3** | READY_VERIFIED | **READY_VERIFIED** | Baixas, transferências e concorrência com `FOR UPDATE` comprovadas no código e em 142 testes. |
| **Venda ➔ OS** | PARTIAL | **CRITICAL_BLOCKED (P0)** | `TriggerOSWorkflowAsync` é mock; a OS não é criada no PostgreSQL na finalização da venda. |
| **Orçamentos** | PARTIAL | **PARTIAL** | Fluxo de conversão passa por `SalesOrder` e carece de `FOR UPDATE` no momento da conversão. |
| **Financeiro** | PARTIAL | **PARTIAL** | Baixas de recebíveis operacionais, mas descoladas do recálculo de limite em tempo real. |
| **CRM** | PARTIAL | **PARTIAL** | Regras de segmentação prontas; dependente de broker WhatsApp para envio de mensagens. |

---

## 9. CONCLUSÃO E PRÓXIMOS PASSOS

Com esta contraprova detalhada e as correções documentais efetuadas:
1. O defeito oculto no fluxo Venda ➔ OS foi desmascarado antes de avançar para código.
2. A mecânica real da idempotência e da conversão de orçamentos foi dissecada e comprovada no código local.
3. Todas as inconsistências metodológicas de banco e contagens foram sanadas.

O Gate Operacional 01 está agora fundamentado sobre a **realidade do código local**. Aguardo as diretrizes da Diretoria para liberação da **Etapa 2 — Fundação e Segurança** ou inclusão do saneamento do fluxo Venda ➔ OS no início do plano de correções.
