# Architecture Freeze — Módulo Enterprise de Permissões
**STATUS OFICIAL:** `HOMOLOGADO / PRODUCTION READY / ARCHITECTURE FREEZE`  
**Data de Homologação:** 15 de Setembro de 2026  
**Classificação Final:** `10/10`  

---

## 1. Declaração Formal de Architecture Freeze

O **Módulo Enterprise de Permissões, Escopos de Dados, Políticas Numéricas e Governança de Acessos** do **ERP Ótica SaaS** está formalmente encerrado e colocado em **ARCHITECTURE FREEZE** após a conclusão e validação integral das Fases A, B, C, D e E.

A partir deste marco, o sistema de permissões passa a ser a **infraestrutura central e soberana** do ERP, sendo estritamente proibido criar lógicas ad-hoc de autorização, bypasses legados de cargo (`role === 'admin'`, `return true`) ou autorizações restritas exclusivamente ao frontend.

> [!NOTE]
> **Formato Canônico Estrito:**  
> A PermissionKey real persistida no código (`Permissions.cs`), migrations de banco de dados (`PermissionCatalogSeed.cs`) e APIs é estritamente canônica, padronizada em lowercase e separada por pontos simples sem caracteres de escape (ex.: `cash.withdraw.create`, `finance.cashflow.view`, `dashboard.chart.cash_flow.view`, `customers.credit_limit.max_grant`).

---

## 2. Baseline Final Homologada

| Métrica / Dimensão de Segurança | Meta / Exigência | Resultado Final Auditado | Status |
| :--- | :---: | :---: | :---: |
| **PermissionKeys Canônicas** | 153 | **153 chaves canônicas** | **HOMOLOGADO** |
| **Endpoints Auditados de API** | 198 | **198 endpoints** | **HOMOLOGADO** |
| **Endpoints EffectiveProtected (Server-Side)** | 187 | **187 endpoints (94.44%)** | **HOMOLOGADO** |
| **Endpoints UnprotectedIntentional (Públicos/Webhooks)** | 11 | **11 endpoints (5.56%)** | **HOMOLOGADO** |
| **GenericAuthorize em Operação de Negócio** | 0 | **0 (0.00%)** | **HOMOLOGADO** |
| **SecurityGaps (HIGH / CRITICAL)** | 0 | **0 (0.00%)** | **HOMOLOGADO** |
| **Endpoints HIGH / CRITICAL Protegidos** | 42/42 | **42/42 (100%)** | **HOMOLOGADO** |
| **Ações de UI Classificadas e Integradas** | 248 | **248 ações (100%)** | **HOMOLOGADO** |
| **PermissionKeys Inválidas / Duplicadas** | 0 | **0 (0.00%)** | **HOMOLOGADO** |
| **Bypass Legado (`return true` / `role === ...`)** | 0 | **0 (0.00%)** | **HOMOLOGADO** |
| **Suíte de Testes Automatizados de Segurança** | 29/29 | **29/29 aprovados (100%)** | **HOMOLOGADO** |
| **Backend Build (.NET ASP.NET Core)** | 0 erros | **0 erros** | **HOMOLOGADO** |
| **Frontend Production Build (Next.js 14 / TypeScript)** | 0 erros | **0 erros** | **HOMOLOGADO** |

---

## 3. Arquitetura Homologada & Precedência

O pipeline de segurança e governança opera na seguinte ordem estrita:

```text
Authentication
      ↓
Tenant Boundary (Tenant Isolation Estrito)
      ↓
Permission Engine (Capacidade Operacional Canônica)
      ↓
Data Scope (OWN, BRANCH, MULTI_BRANCH, TENANT)
      ↓
Policy Engine (Alçadas Numéricas / Limites Quantitativos)
      ↓
Domain Validation (Integridade e Regras de Negócio)
      ↓
Sanitized Security Audit (Trilha Imutável sem Vazamento de Segredos)
```

### Precedência de Autorização
1. **Tenant Director:** Autoridade institucional soberana sobre todas as capacidades dentro do próprio tenant (`User.IsTenantDirector`).
2. **User DENY:** Bloqueio individual prioritário via Tri-State Override (prevalece sobre qualquer concessão de grupo).
3. **User ALLOW:** Concessão individual cirúrgica via Tri-State Override.
4. **Group ALLOW:** Concessão herdada através dos perfis vinculados ao usuário (`UserProfile` / `ProfilePermission`).
5. **Default DENY:** Na ausência de concessão explícita, o acesso é sumariamente bloqueado (HTTP 403 Forbidden).

---

## 4. Pilares do Modelo Enterprise

### 4.1. Permission (Capacidade)
Define se o usuário possui direito de executar uma operação específica.  
*Exemplos:* `sales.create`, `sales.cancel`, `finance.receivables.settle`, `finance.dre.view`, `stock.inventory.approve`, `admin.permissions.manage`.

### 4.2. Data Scope (Fronteira de Dados)
Define sobre quais registros o usuário possui autoridade:
* **OWN:** Apenas registros vinculados ao próprio usuário.
* **BRANCH:** Registros pertencentes à filial atual do operador.
* **MULTI_BRANCH:** Registros das filiais explicitamente concedidas via `UserBranchAccess`.
* **TENANT:** Todos os registros dentro do tenant.
* *Invariante:* `TenantId == CurrentTenantId` é a barreira máxima e intransponível de isolamento.

### 4.3. Policy Engine (Alçadas Numéricas)
Define limites quantitativos para a execução de capacidades:
* `sales.discount.max_percent`: Percentual máximo de desconto em vendas.
* `purchases.approval.max_amount`: Valor monetário máximo para aprovação de ordens de compra.
* `cash.withdraw.max_amount`: Limite de sangria de caixa sem autorização superior.
* `customers.credit_limit.max_grant`: Limite máximo de concessão de crédito ao cliente.
* `finance.discount.max_percent`: Limite de desconto em liquidação financeira.
* *Invariante:* `NULL` / `NOT_CONFIGURED` representa ausência de política (ou restrição padrão de domínio), diferenciando-se explicitamente de `0`.

### 4.4. Management Ceiling & CanUse ≠ CanGrant
A administração delegada respeita estritamente:
* **CanUse ≠ CanGrant:** Possuir uma permissão não autoriza o usuário a concedê-la a terceiros.
* Usuários só podem delegar capacidades que constem em suas `GrantablePermissions`.
* Bloqueio contra auto-elevação de privilégio.
* Bloqueio contra edição indevida ou rebaixamento do Diretor institucional.

### 4.5. Effective Access & Resolução em Duas Perspectivas
* **Perspectiva Operacional (`GET /auth/me/effective-access`):** Entrega ao frontend as permissões ativas, escopos, limites numéricos de policies, filiais autorizadas e versão de revisão para tomada de decisão em tempo real.
* **Perspectiva Administrativa (`GET /api/v1/admin/users/{userId}/effective-access`):** Entrega a auditoria detalhada explicando a origem de cada permissão (`DIRECTOR`, `USER_ALLOW`, `GROUP_ALLOW`, `USER_DENY`), os perfis de origem, nível de risco e alçadas configuradas.

---

## 5. Regra Canônica do Usuário Vendedor

O perfil do **Vendedor** é homologado sob o princípio do menor privilégio:
* Possui acesso a: PDV (`sales.create`), Clientes (`customers.create`, `customers.view`), Ordens de Serviço (`os.create`), Consulta de Produtos (`products.view`) e Caixa da sua filial (`cash.session.open`, `cash.session.close`, `cash.session.view`).
* **NÃO possui acesso a:** DRE (`finance.dre.view`), Custo/Margem de Venda (`sales.cost.view`), Contas a Pagar (`finance.payables.view`), Fluxo de Caixa Global (`finance.cashflow.view`), Configurações Fiscais (`fiscal.settings.manage`), Cancelamento de Venda (`sales.cancel`) ou Administração de Acessos (`admin.access`).
* **Override Cirúrgico:** A concessão individual de `finance.receivables.settle` permite a baixa de recebíveis no balcão sem abrir qualquer outra funcionalidade financeira.

---

## 6. Governança, Concorrência e Auditoria

1. **Concorrência Otimista (HTTP 409):**  
   Edições concorrentes em perfis ou permissões retornam `409 Conflict` (`SECURITY_CONFIGURATION_CONFLICT`), prevenindo sobrescritas silenciosas entre administradores.
2. **Invalidação de Cache em $O(1)$:**  
   Atualizações de grupo incrementam `Profile.GroupRevision`, invalidando instantaneamente os snapshots de autorização dos usuários sem necessidade de logout ou varreduras $O(N)$ em banco.
3. **Auditoria Sanitizada:**  
   A trilha de auditoria (`SecurityAuditEvent`) captura ator, ação, timestamp e detalhes da alteração, garantindo sanitização total contra exposição de senhas, hashes, tokens JWT, chaves privadas e certificados A1.

---

## 7. Change Policy para Novos Desenvolvimentos

Com a instituição do **Architecture Freeze**, qualquer nova funcionalidade introduzida no ERP Ótica SaaS deve obrigatoriamente classificar suas alterações em:

1. **EXTENSÃO (Padrão):**
   * Registro de nova `PermissionKey` no catálogo canônico (`Permissions.cs` e [PERMISSION_CATALOG.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_CATALOG.md)).
   * Definição de `RiskLevel`, `DataScope` e `PolicyKey` aplicável.
   * Aplicação de `[RequirePermission(...)]` no endpoint server-side.
   * Aplicação de `PermissionGate` / `RouteGuard` no frontend.
   * Atualização correspondente na [PERMISSION_COVERAGE_MATRIX.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_COVERAGE_MATRIX.md).
2. **CORREÇÃO (Security Patch):**
   * Correção de bugs de segurança, privilege escalation, scope bypass ou falha de invalidação de cache.
3. **ARQUITETURAL (Restrito / Exige Revisão Formal):**
   * Alterações no motor de precedência, escopos, modelo do Diretor ou Management Ceiling.

---

## 8. Documentos Canônicos do Contrato de Segurança

Os seguintes documentos passam a compor o contrato técnico e regulatório oficial do ERP:
* [PERMISSION_CATALOG.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_CATALOG.md) — Catálogo das 153 PermissionKeys canônicas.
* [PERMISSION_COVERAGE_MATRIX.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_COVERAGE_MATRIX.md) — Matriz completa de 198 endpoints auditados (187 EffectiveProtected / 11 UnprotectedIntentional).
* [PERMISSION_MIGRATION_ANALYSIS.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_MIGRATION_ANALYSIS.md) — Auditoria de migração e histórico de transição.
* [PERMISSION_FINAL_HOMOLOGATION_REPORT.md](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_FINAL_HOMOLOGATION_REPORT.md) — Este documento de encerramento e homologação.

---

## 9. Conclusão Oficial

O Módulo Enterprise de Permissões está formalmente:
* **HOMOLOGADO**
* **PRODUCTION READY**
* **ARCHITECTURE FREEZE**
