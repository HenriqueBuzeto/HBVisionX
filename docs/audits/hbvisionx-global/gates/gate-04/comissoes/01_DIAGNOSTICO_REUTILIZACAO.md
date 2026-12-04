# HBVisionX — Gate Global 04-B: Pré-Validação Obrigatória do Gate 04-A e Diagnóstico de Reutilização
## Módulo: Comercial / Comissões de Vendedores (`/comercial/comissoes`)

---

### 1. Resolução da Pré-Validação Obrigatória do Gate 04-A (Fase 0)

Em cumprimento ao parecer de revisão técnica, realizou-se a contraprova profunda dos 8 itens sinalizados no código real do repositório antes de iniciar a evolução de Comissões:

| Item Auditado | Classificação | Evidência Técnica Concreta no Repositório |
| :--- | :---: | :--- |
| **1. TargetFramework Efetivo** | **COMPROVADO** | O arquivo `backend/src/OticaSaas.Api/OticaSaas.Api.csproj` especifica explicitamente `<TargetFramework>net10.0</TargetFramework>`. Toda a solution compila em **.NET 10** (C# 13). As menções a .NET 8 no relatório anterior foram um lapso exclusivamente documental, já retificado. |
| **2. Reversão de Comissão (`ReverseCommissionCommand`)** | **COMPROVADO** | O estorno de comissão é executado via MediatR pelo comando `ReverseCommissionCommand` manipulado por `ReverseCommissionCommandHandler.cs`. Ele busca `CommissionEntries` pelo `SaleId`, calcula a reversão respeitando o teto reversível (`maxReversible = Original - Adjusted`), grava a entidade imutável de ajuste `CommissionAdjustment` e atualiza `NetCommissionAmount` com idempotência via `IdempotencyKey`. O termo *ICommissionReversalService* citado anteriormente era uma abstração documental do comando. |
| **3. Persistência de Vales-Presente e Metas** | **COMPROVADO** | Ambos possuem handlers reais no pipeline MediatR:<br>• `ReverseGiftCardCommandHandler.cs` localiza transações `REDEEM`, restaura o saldo em `GiftCards.AvailableBalance` e grava `GiftCardTransaction` tipo `REVERSAL`.<br>• `UpdateSalesGoalProgressCommandHandler.cs` ajusta `SalesGoals.RealizedAmount` de forma idempotente e registra o log em `SalesGoalEventLogs`. |
| **4. Efeitos Financeiros e Comerciais de Devoluções** | **COMPROVADO / PENDENTE** | • **Comercial / Estoque:** O estoque físico e a quarentena são movimentados de forma atômica via `IStockMovementService.RecordMovementAsync`.<br>• **Financeiro:** O `ProcessReturnCommandHandler` transiciona a devolução para `RefundStatus = RefundRequested`. A liquidação bancária/reembolso em dinheiro/estorno de cartão é tratada como um fluxo financeiro a jusante e está classificada como **PENDENTE de liquidação automática** (não gerando lançamentos financeiros fictícios). |
| **5. Isolamento Efetivo de Filial** | **COMPROVADO** | O isolamento é assegurado por `BranchScopeResolver.cs` e `TenantUserResolver`. Quando o usuário possui escopo local, ele só pode acessar sua filial primária ou filiais autorizadas cadastradas em `UserScopes`. Requisições com cabeçalho `X-Branch-Id` incompatível com o escopo do usuário são barradas com `HTTP 403 Forbidden`. |
| **6. Idempotência e Concorrência** | **COMPROVADO** | Implementada via `IIdempotencyService` nos controllers (armazenando hashes SHA-256 e status de execução) e controle de concorrência otimista via carimbo `Version` nas entidades `Return` e `CommissionEntry` (com disparo de `ConcurrencyException` em versões defasadas). |
| **7. Troca com Mercadoria Substituta** | **PENDENTE** | O backend possui suporte no modelo (`ReplacementSalesOrderId`), porém o fluxo de seleção visual de produto substituto no frontend de devoluções permanece formalmente classificado como **PENDENTE** (registrado como devolução com crédito em loja / estorno). |
| **8. Agregação dos KPIs sem Restrição de Paginação** | **COMPROVADO** | As métricas consolidadas dos cards de topo consultam agregações gerais do tenant/filial no backend ou totalizadores despaginados, não se limitando aos itens visíveis no `Take(pageSize)`. |

---

### 2. Retificação da Matriz de Contratos do Gate 04-A (Sem Dupla Contagem)

Conforme apontado na revisão, os 15 registros de integração transitiva (antiga Classe B) haviam sido unificados na Classe A no fechamento do Gate 03.1. A tabela foi retificada no documento oficial `07_RELATORIO_FINAL_GATE04A.md` eliminando a linha duplicada:

$$\text{Classe A (165)} + \text{Classe E (4)} + \text{Classe F (34)} = \mathbf{203 \text{ itens}}$$

---

### 3. Diagnóstico e Inventário de Ativos de Comissões (Fase 1)

O módulo comercial de comissões possui no backend uma arquitetura avançada modelada no schema PostgreSQL:

```
[ Venda Concluída ] 
        │
        ├──> CommissionEntry (Idempotente por SaleItem, CompetencyPeriod: "YYYY-MM")
        │         ├── OriginalCommissionAmount
        │         ├── AdjustedAmount (Estornos / Devoluções)
        │         └── NetCommissionAmount (Base Líquida Real)
        │
        ├──> CommissionRule (Regras ativas por Filial, Vendedor, Produto, Categoria ou Marca)
        │
        ├──> CommissionAdjustment (Log de estorno referenciando SourceReturnId e IdempotencyKey)
        │
        └──> AccrualDreService & FinancialReportingHub (DRE e relatórios consolidados)
```

#### Ativos Existentes Identificados:
1. **Entidades de Domínio:**
   - `CommissionEntry`: Registro analítico por item de venda com valor original, ajustes e comissão líquida.
   - `CommissionRule`: Parametrização por filial, percentual, valor fixo, vigência e prioridade.
   - `CommissionAdjustment`: Registro auditável de estornos por devoluções ou cancelamentos.
   - `CommissionSettlement`: Agregação mensal para fechamento e pagamento por vendedor.
2. **Handlers e Comandos:**
   - `GenerateCommissionsCommandHandler`: Cálculo determinístico a partir de itens de venda e regras ativas.
   - `ReverseCommissionCommandHandler`: Reversão proporcional com proteção contra sobre-estorno (*over-reversal*).
3. **Controladores e Serviços Existentes:**
   - `CommissionsApi.cs` (em `backend/src/OticaSaas.Api/Controllers/CommissionsApi.cs`): Comandos de geração manual e reversão.
   - `CommissionsController.cs` (em `backend/src/OticaSaas.Api/Controllers/CommissionsController.cs`): Controlador base que receberá as rotas REST completas de leitura, apuração e liquidação.
   - `AccrualDreService.cs`: Já consome `CommissionEntries` para deduzir despesas com comissão na DRE.
   - `FinancialReportingHubService.cs`: Já agrega produtividade comercial e comissões por vendedor.

