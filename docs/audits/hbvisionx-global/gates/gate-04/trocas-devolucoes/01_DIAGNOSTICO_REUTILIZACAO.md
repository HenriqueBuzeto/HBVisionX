# HBVisionX — Gate Global 04-A: Diagnóstico e Reutilização de Ativos
## Módulo: Comercial / Trocas e Devoluções (`/comercial/trocas-devolucoes` e `/nova`)

---

### 1. Contexto e Objetivo da Auditoria de Ativos

O **Gate Global 04-A** tem por finalidade desmantelar o mock estático do módulo comercial de Trocas e Devoluções, promovendo a integração ponta a ponta com persistência em banco de dados relacional (PostgreSQL), isolamento rigoroso multi-tenant e multi-filial, garantia transacional e rastreabilidade por auditoria.

Antes de qualquer implementação, realizou-se um inventário minucioso do repositório para evitar duplicação desnecessária de código, aproveitando ao máximo a infraestrutura enterprise já existente no HBVisionX.

---

### 2. Ativos Existentes Identificados no Backend (.NET 8 / EF Core)

O backend já contava com um arcabouço robusto e avançado para Devoluções no namespace `OticaSaas.Application.Modules.Returns` e `OticaSaas.Domain.Entities.Returns`:

| Ativo Backend Existente | Caminho no Repositório | Responsabilidade e Capacidade Operacional |
| :--- | :--- | :--- |
| **Entidade `Return`** | `backend/src/OticaSaas.Domain/Entities/Returns/Return.cs` | Entidade raiz agregada contendo `ReturnNumber`, `TenantId`, `BranchId`, `SaleId`, `CustomerId`, `Status`, `Origin`, `RefundMethod`, `Items`, `EventLogs`, `ProcessedAtUtc`, etc. Herda de `AuditableEntity` (`TenantEntity`). |
| **Entidade `ReturnItem`** | `backend/src/OticaSaas.Domain/Entities/Returns/ReturnItem.cs` | Detalhamento do item: `SaleItemId`, `ProductId`, `ProductNameSnapshot`, `Quantity`, `UnitPriceSnapshot`, `Condition`, `InventoryDisposition`, `RestockedAtUtc`, etc. |
| **Entidade `ReturnEventLog`** | `backend/src/OticaSaas.Domain/Entities/Returns/ReturnEventLog.cs` | Log cronológico imutável de eventos: `Created`, `Processed`, `Cancelled`, `Rejected`, com payload contextual `MetadataJson`. |
| **Entidade `ReturnSequence`** | `backend/src/OticaSaas.Domain/Entities/Returns/ReturnSequence.cs` | Controle sequencial e atômico da numeração legível `DEV-YYYYMM-XXXX`. |
| **Handler `CreateReturnCommandHandler`** | `backend/src/OticaSaas.Application/Modules/Returns/Handlers/CreateReturnCommandHandler.cs` | Criação transacional de devoluções com validação de elegibilidade e numeração unívoca. |
| **Handler `ProcessReturnCommandHandler`** | `backend/src/OticaSaas.Application/Modules/Returns/Handlers/ProcessReturnCommandHandler.cs` | Efetivação da devolução: movimentação real de estoque (`IStockMovementService`), estorno de comissão (`ICommissionReversalService`), estorno de vale-presente (`IGiftCardReversalService`) e ajuste de metas de vendas (`ISalesGoalAdjustmentService`). |
| **Handler `CancelReturnCommandHandler`** | `backend/src/OticaSaas.Application/Modules/Returns/Handlers/CancelReturnCommandHandler.cs` | Cancelamento de solicitações em status `PENDING_REVIEW` com registro em trilha de auditoria e validação de concorrência otimista. |
| **Controller `ReturnsController`** | `backend/src/OticaSaas.Api/Controllers/ReturnsController.cs` | Controlador REST base contendo as rotas de comando `POST /api/returns`, `POST /api/returns/{id}/process` e `POST /api/returns/{id}/cancel`. |

---

### 3. Gaps e Lacunas Técnicas Identificadas

Apesar da alta sofisticação do motor de processamento (comandos de escrita, cálculo de estoque e idempotência), foram identificadas as seguintes lacunas estruturais:

1. **Ausência de Queries de Leitura (`GET`):**
   - Não havia queries MediatR nem endpoints no backend para listagem paginada/filtrada de devoluções (`GET /api/returns`).
   - Não havia query para obter detalhes estruturados de uma devolução (`GET /api/returns/{id}`).
   - Não havia busca/lookup de vendas originais para alimentar o formulário de devolução (`GET /api/returns/sales/lookup`), calculando quanto restava de saldo devolvível por item.

2. **Políticas de Permissão com Strings Não-Canônicas:**
   - O `ReturnsController` utilizava `[Authorize(Policy = "comercial.devolucoes.processar")]`, destoando da convenção canônica do Gate 03.1 que padronizou `Permissions.Returns.*` (`returns.view`, `returns.create`, `returns.process`, `returns.cancel`).

3. **Inexistência de Rotas BFF (Next.js):**
   - No diretório `app/api/`, inexistiam rotas proxy para `returns`. O frontend consumia arrays estáticos mockados diretamente no componente React.

4. **Frontend 100% Mockado:**
   - A listagem em `/comercial/trocas-devolucoes/page.tsx` utilizava uma constante em memória `MOCK_RETURNS: ReturnItem[]`.
   - O formulário `/comercial/trocas-devolucoes/nova/page.tsx` simulava busca por `setTimeout` e gravava os dados em `console.log`, sem persistência.

---

### 4. Decisão Arquitetural e Reutilização

Em consonância com as diretrizes Enterprise de não reinventar a roda nem alterar estruturas já homologadas:
- **Preservou-se 100%** das entidades do banco de dados e do EF Core (`Return`, `ReturnItem`, `ReturnEventLog`, `ReturnSequence`), mantendo os mapeamentos existentes sem novas migrações destrutivas.
- **Preservou-se 100%** da inteligência de comando (`CreateReturnCommandHandler`, `ProcessReturnCommandHandler`, `CancelReturnCommandHandler`).
- **Implementou-se a camada de leitura faltante** via MediatR (`GetReturnsListQuery`, `GetReturnByIdQuery`, `LookupSaleForReturnQuery` e `ReturnQueriesHandler`) conectada ao mesmo `IOticaSaasDbContext`.
- **Implementou-se o BFF Next.js completo** (`/api/returns/*`) aproveitando o utilitário corporativo `fetchBackendJson` com repasse de autenticação, tenant e cabeçalhos de branch.
- **Substituiu-se o mock do frontend por chamadas REST reativas**, dotadas de estados de carregamento, banners de erro reais e modal de detalhes completo.

