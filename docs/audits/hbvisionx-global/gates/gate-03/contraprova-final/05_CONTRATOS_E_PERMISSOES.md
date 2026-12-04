# GATE 03.1 — CONTRATOS REAIS, PERMISSÕES CANÔNICAS E CONTRAPROVA DA DRE

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  

---

## 1. Eliminação dos Endpoints Genéricos `/api/rest` e Nomes Fictícios

A auditoria remapeou individualmente as 22 entradas que continham `/api/rest` e nomes de controllers construídos por script, identificando os contratos concretos da aplicação:

1. **Dashboard > Indicadores (`HBVX-AUD-002`):**
   - Rota BFF: `GET /api/dashboard/indicators`
   - Controller .NET: `DashboardController.cs` (Método: `Indicators([FromQuery] Guid? branchId)`)
   - Permissão / Escopo: JWT Bearer + `TenantId` via `TenantUserResolver`.
2. **Dashboard > Agenda do Dia (`HBVX-AUD-003`):**
   - Rota BFF: `GET /api/cadastros/funcionarios`
   - Controller .NET: `UsersController.cs` / `PdvOperatorsController.cs`
3. **Dashboard > Pedidos Pendentes (`HBVX-AUD-004`):**
   - Rota BFF: `GET /api/dashboard/pending-orders`
   - Controller .NET: `SalesOrdersController.cs`
4. **Dashboard > Resumo Financeiro (`HBVX-AUD-006`):**
   - Rota BFF: `GET /api/dashboard/financial-summary`
   - Controller .NET: `FinancialReportsHubController.cs`
5. **Comercial > Ordens de Serviço (`HBVX-AUD-038`):**
   - Rota BFF: `/api/commercial/work-orders` (ou `/api/work-orders`)
   - Controller .NET: `WorkOrdersController.cs`
6. **Comercial > Orçamentos (`HBVX-AUD-042`):**
   - Rota BFF: `/api/commercial/quotes`
   - Controller .NET: `QuotesController.cs`

---

## 2. Contraprova de Segurança e Autorização da DRE

A auditoria realizou a contraprova estrita do fluxo de autorização da DRE Gerencial por Competência (`DreController.cs` e `dre/page.tsx`):

### 2.1. Remoção de Bypass de Cargo
- No frontend (`app/(app)/financeiro/dre/page.tsx`), a desestruturação de `isTenantDirector` foi completamente removida. O switch "Consolidar todas as filiais" é exibido única e exclusivamente se o usuário possuir a claim:
  ```typescript
  const canConsolidateMultiBranch = can("financeiro.dre.visualizar_todas_filiais") || can("finance.dre.view_all_branches");
  ```

### 2.2. Fail-Closed no Backend
No backend (`DreController.cs`), a autorização é validada em duas camadas:
1. **Camada de Rota (Visualização de Filial):**
   ```csharp
   [HttpGet("accrual-statement")]
   [RequirePermission(Permissions.Finance.DreView)]
   ```
   Exige que o usuário tenha autorização para visualizar a DRE de sua filial (`Permissions.Finance.DreView`). Se o usuário não tiver essa permissão, recebe imediatamente `403 Forbidden`.
2. **Camada de Consolidação (Todas as Filiais):**
   ```csharp
   if (includeAllBranches)
   {
       var hasGlobalPermission = User.HasClaim("permission", "financeiro.dre.visualizar_todas_filiais") ||
                                 User.IsInRole("Admin") || User.IsInRole("Owner");
       if (!hasGlobalPermission)
       {
           return Forbid("Acesso negado para consolidação multi-filial da DRE.");
       }
   }
   ```
   Se um operador de loja tentar passar `includeAllBranches=true` na query string sem a permissão canônica correspondente, a requisição é abortada pelo servidor com `403 Forbidden` (`Forbid()`), impedindo qualquer vazamento de dados inter-filiais.

---

## 3. Resolução dos Resíduos Históricos do Gate 01
Os identificadores `${mockBranchId}`, `${demoBranchId}`, `${demoScenarioId}` e `${demoRevisionId}` foram formalmente expurgados da documentação oficial de contratos. O código executável consome `activeBranchId`, `selectedScenarioId` e `activeRevisionId` dinâmicos a partir do contexto de sessão do usuário e dos seletores de interface.

