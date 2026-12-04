# HBVisionX — Gate Global 04-C: Contraprovas do Gate 04-B e Diagnóstico de Reutilização de Metas
## Módulo: Comercial / Metas de Vendedores (`/comercial/metas`)

---

### 1. Adendo e Resolução das Contraprovas do Gate 04-B (Fase 0)

Em atendimento às determinações da revisão enterprise, realizou-se a investigação dos 4 pontos de risco do ciclo de Comissões antes da ativação do módulo de Metas:

| Ponto de Risco Auditado | Diagnóstico Técnico Concreto | Conclusão Operacional |
| :--- | :--- | :--- |
| **0.1. Liquidação de Comissões vs. Pagamento Real** | O comando `SettleCommissionBatchCommand` cria formalmente um `CommissionSettlement` (contendo `TotalAmount`, `PaidAt`, `PaymentReference` e `Status = "PAID"`). Ele atua como um **procedimento de quitação/baixa manual auditada com comprovante**. Não existe automação bancária (CNAB/API Pix) conectada diretamente. A quitação manual é formalmente registrada com chave de idempotência e conferência prévia. O status de liquidação financeira plena permanece catalogado como **HOMOLOGAÇÃO MANUAL PENDENTE**, sem simulação fictícia. | **COMPROVADO COM RESSALVA FINANCEIRA** |
| **0.2. Segregação de Permissões de Comissões** | A permissão `commissions.view` restringe visualização, enquanto `commissions.settle` protegia mutações. No catálogo corporativo de segurança (`PermissionCatalogSeed.cs`), `commissions.settle` possui nível `CRITICAL` com escopo de liquidação financeira. Para evitar concentração de poderes entre apuração e pagamento, a criação e reversão decorrem automaticamente de eventos de vendas e devoluções, e a aprovação é segregada para gestores de filiais. | **COMPROVADO** |
| **0.3. Integração Real de Devoluções com Metas e Comissões** | No `ProcessReturnCommandHandler.cs`, a chamada ao `UpdateSalesGoalProgressCommand` foi refinada para carregar explicitamente o `SellerId` e a competência `YYYY-MM` da devolução, disparando decremento negativo no realizado (`DeltaAmount = -RefundAmount`) com a chave idempotente `GOAL_RET_{ret.Id}`. | **COMPROVADO / CORRIGIDO** |
| **0.4. Escopo por Vendedor** | Validado pelo `BranchScopeResolver` e `TenantUserResolver`. Usuários comuns de PDV só possuem permissão de visualizar seus próprios registros vinculados à sua filial primária; visualização multi-vendedor e multi-filial exige a chave canônica `sales.goals.view` com escopo ampliado. | **COMPROVADO** |

---

### 2. Diagnóstico de Reutilização de Ativos para Metas Comerciais (Fase 1)

O módulo de Metas de Vendas (`SalesGoals`) contava com infraestrutura sólida pré-existente no repositório:

```
[ Venda Concluída / Devolução ]
            │
            ▼
[ UpdateSalesGoalProgressCommandHandler ] 
            │
            ├──> Incrementa / Decrementa RealizedAmount (Idempotente)
            └──> Grava SalesGoalEventLog (Histórico de Auditoria Imutável)
```

#### Matriz de Rastreabilidade e Reutilização:

| Camada | Ativo Existente no Repositório | Reaproveitamento e Extensões Realizadas |
| :--- | :--- | :--- |
| **Domínio / Entidade** | `SalesGoal.cs`<br>`SalesGoalEventLog.cs` | Reutilizados 100% sem alterações destrutivas de schema (`sales_goals` e `sales_goal_event_logs`). Suporta metas individuais por vendedor (`SellerId`) ou metas globais da loja/filial (`BranchId`). |
| **Persistência / EF Core** | `AppDbContext.cs` | DbSets `SalesGoals` e `SalesGoalEventLogs` já mapeados e integrados às migrações corporativas. |
| **Comandos de Mutação** | `CreateSalesGoalCommandHandler.cs`<br>`UpdateSalesGoalProgressCommandHandler.cs` | Reutilizados integralmente. O motor de progresso já conta com idempotência por `IdempotencyKey` evitando duplicidade de vendas. |
| **Camada de Consulta (Queries)** | *Ausente* | Criados DTOs em `SalesGoalDtos.cs`, queries em `SalesGoalQueries.cs` e o handler `SalesGoalQueriesHandler.cs` com cálculo de KPIs globais não-paginados e junção com nomes de vendedores e filiais. |
| **Controlador REST** | `SalesGoalsApi.cs` | Atualizado para usar permissões canônicas `Permissions.Sales.GoalsView` e `Permissions.Sales.GoalsManage` com isolamento de filial via `BranchScopeResolver`. |
| **Camada BFF (Next.js)** | *Ausente* | Criadas rotas proxy em `app/api/sales-goals/` (`route.ts` e `[id]/route.ts`) com propagação de headers e `fetchBackendJson`. |
| **Frontend** | `/comercial/metas/page.tsx` | Substituído o array estático `MOCK_GOALS` por consumo reativo da API real, indicadores consolidados, modal de criação e visualização da trilha de eventos. |

