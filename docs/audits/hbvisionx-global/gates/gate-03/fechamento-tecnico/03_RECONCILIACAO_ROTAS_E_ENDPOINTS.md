# GATE 03.1 — RESOLUÇÃO DAS 10 ROTAS E ELIMINAÇÃO DE ENDPOINTS GENÉRICOS

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Classificação:** Prioridade P1 — Integridade de Roteamento e Fidelidade Documental  

---

## 1. Reconciliação das 10 Rotas Divergentes do Gate 02

A auditoria identificou que 10 registros da planilha anterior mantinham a rota original pré-Gate 02 na coluna de rota. A nova matriz mestre `02_MATRIZ_FINAL_RECONCILIADA.csv` unificou a semântica, discriminando explicitamente `rota_original` e `rota_canonica_atual`:

| ID Item | Item do Menu | Rota Original (Pré-Gate 02) | Rota Canônica Atual (Gate 02/03.1) | Arquivo Físico no App Router |
|---|---|---|---|---|
| **HBVX-AUD-063** | Ordens de serviço | `/ordens-laboratorio/ordens-servico` | `/comercial/ordens-servico` | `app/(app)/comercial/ordens-servico/page.tsx` |
| **HBVX-AUD-067** | Status de produção | `/ordens-laboratorio/status-producao` | `/laboratorio/fila-producao` | `app/(app)/laboratorio/fila-producao/page.tsx` |
| **HBVX-AUD-068** | Fila de montagem | `/ordens-laboratorio/fila-montagem` | `/comercial/montagem` | `app/(app)/comercial/montagem/page.tsx` |
| **HBVX-AUD-070** | Conferência | `/ordens-laboratorio/conferencia` | `/laboratorio/conferencia-tecnica` | `app/(app)/laboratorio/conferencia-tecnica/page.tsx` |
| **HBVX-AUD-109** | Configuração fiscal | `/fiscal/configuracoes` | `/settings/fiscal` | `app/(app)/settings/fiscal/page.tsx` |
| **HBVX-AUD-113** | Regras tributárias | `/fiscal/regras-tributarias` | `/settings/fiscal/tax` | `app/(app)/settings/fiscal/tax/page.tsx` |
| **HBVX-AUD-114** | NFC-e (Configuração) | `/fiscal/nfce` | `/settings/fiscal/nfce` | `app/(app)/settings/fiscal/nfce/page.tsx` |
| **HBVX-AUD-115** | NF-e (Configuração) | `/fiscal/nfe` | `/settings/fiscal/nfe` | `app/(app)/settings/fiscal/nfe/page.tsx` |
| **HBVX-AUD-119** | XML emitidos | `/fiscal/xml-emitidos` | `/fiscal/documentos?tipo=emitidos` | `app/(app)/fiscal/documentos/page.tsx` |
| **HBVX-AUD-121** | Certificado digital | `/fiscal/certificado-digital` | `/settings/fiscal/certificate` | `app/(app)/settings/fiscal/certificate/page.tsx` |

---

## 2. Eliminação de Strings Genéricas (`/api/rest` e `N/A OU DADOS LOCAIS`)

Todas as 22 ocorrências de `/api/rest` e as 31 ocorrências de `N/A OU DADOS LOCAIS` foram auditadas e substituídas pelos seus respectivos contratos reais:
1. **Módulo de Estoque:** Mapeado para `StockController.cs` e rotas oficiais (`/api/stock/products`, `/api/stock/movements`, `/api/stock/adjustments`, `/api/stock/transfers`, `/api/stock/reservations`, etc.).
2. **Módulo CRM:** Mapeado para `CrmController.cs` (`/api/crm/customers/portfolio`, `/api/crm/campaigns`, `/api/crm/recall-reminders`, `/api/crm/loyalty`, `/api/crm/nps`).
3. **Módulo de Administração & Logs:** Mapeado para `AdminUsersController.cs`, `AdminAuditController.cs` e `AdminSecurityPoliciesController.cs`.
4. **Módulo de Configurações:** Mapeado para `SettingsCompanyController.cs`, `SettingsBranchesController.cs` e `FiscalSettingsController.cs`.

---

## 3. Identificação Nominal de DTOs e PermissionKeys

A nova matriz documenta de forma explícita:
- **`request_dto`:** Especificado nominalmente para operações de escrita (`CreateReceivableDto`, `NfceIssueCommand`, `StockAdjustmentCommand`, etc.) e registrado como `none` para consultas `GET` sem body.
- **`response_dto`:** Especificado com o DTO de retorno de cada endpoint (`ReceivableResponseDto`, `DashboardIndicatorsDto`, `CashSessionDto`, etc.).
- **`permission_key_efetiva`:** Cada linha possui sua chave canônica associada (`customers.view`, `sales.manage`, `finance.dre.view`, `stock.adjust.manage`, `admin.users.manage`, etc.), eliminando genéricos "RequirePermission" soltos.

