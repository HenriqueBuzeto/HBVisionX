# Relatório de Homologação da Sprint 4.1A — Customer Experience (Rastreamento Público)

Este documento atesta a conclusão, regras de negócios codificadas e testes implementados para homologar a Sprint 4.1A.

---

## 1. Arquivos Modificados/Criados

* **Entidades de Domínio**:
  * [OpticalWorkOrder.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/OpticalWorkOrder.cs) — Adicionou propriedade `TrackingCode` string e gerador aleatório criptograficamente seguro.
* **Persistência**:
  * [AppDbContext.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs) — Configuração de índice único global em `tracking_code`.
  * [20260626204400_AddSprint41AWorkOrderTrackingCode.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Migrations/20260626204400_AddSprint41AWorkOrderTrackingCode.cs) — Script de migração do banco com índice e população de dados legados.
* **Camada de Aplicação (Application)**:
  * [CustomerTimelineService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Services/CustomerExperience/CustomerTimelineService.cs) — Serviço de tradução de timelines internas em mensagens compreensíveis.
* **Controladores/Endpoints & Rate Limiting**:
  * [PublicTrackingRateLimiter.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Common/PublicTrackingRateLimiter.cs) — Limitação de taxa em memória cache.
  * [Program.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Program.cs) — Registrou serviços DI no container da API.
  * [CustomerTrackingController.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CustomerTrackingController.cs) — Endpoint anônimo e higienizado para rastreamento de OS.
  * [CustomerDocumentController.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CustomerDocumentController.cs) — Endpoint de download auditado de comprovantes públicos.
* **Testes**:
  * [Sprint41ATests.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/Sprint41ATests.cs) — 9 novos testes da jornada pública.

---

## 2. Endpoints Implementados

1. **GET `/api/public/work-orders/{trackingCode}`**:
   * Busca anônima case-insensitive da OS por código alfanumérico amigável (ex: `OR-2026-X8Y7W2Z9`).
   * Retorna DTO público com timeline amigável traduzida na Application. Oculta chaves primárias, GUIDs, dados financeiros, CPFs e metadados de tenant. Nome do cliente é mascarado (ex: "Henrique B.").
   * Loga o visualizador no `AuditEvent` com a ação `tracking.viewed` de forma anônima.
2. **GET `/api/public/documents/{trackingCode}/download?type={docType}`**:
   * Permite download anônimo de arquivos apenas para os tipos públicos autorizados: `warranty` (garantia), `delivery_receipt` (comprovante de entrega) e `summary` (resumo da OS).
   * Qualquer outro tipo retorna `400 BadRequest`.
   * Loga a ação no `AuditEvent` com `document.downloaded`.

---

## 3. Cobertura de Testes Automatizados (xUnit)

A classe `Sprint41ATests` valida:
1. `Tracking_RetrievesPublicWorkOrder_WithValidTrackingCode`
2. `Tracking_FailsWith404Generic_WithInvalidTrackingCode`
3. `Tracking_TimelineIsTranslatedToFriendlyLanguage`
4. `Tracking_NeverExposesInternalSensitiveData`
5. `Tracking_RequiresNoAuthentication`
6. `Documents_AuditLogsDownloadedDocuments`
7. `Documents_BlocksPrivateDownloads_WithoutLogin`
8. `Tracking_AllowsMascaradCustomerName`
9. `Tracking_EnforcesRateLimitOnPublicEndpoint`

---

## 4. Riscos Remanescentes e Mitigações

* **Fuga de Informações do Tenant**: A higienização estrita pelo mapeamento direto das propriedades do DTO garante que dados de TenantId e IDs de banco de dados nunca cheguem ao usuário anônimo.
* **Rate-Limit em Memória**: Em ambientes distribuídos de alta escala, o ideal é usar Redis para persistir os contadores de rate limit, mas a solução atual em `IMemoryCache` atende perfeitamente à homologação e primeiras operações piloto.

---

## 5. Checklist de Aceite

* [x] Propriedade `TrackingCode` alfanumérica única adicionada na OS.
* [x] Migração de banco criada com índice único global e preenchimento de códigos legados.
* [x] `CustomerTimelineService` implementado na camada `Application`.
* [x] Endpoint público de rastreamento com busca case-insensitive e DTO sem IDs/faturamento.
* [x] Nome do cliente mascarado de forma segura no DTO.
* [x] Document Center público limitado a garantia/entrega/resumo e com auditoria `document.downloaded`.
* [x] Rate limit implementado sobre os endpoints de rastreamento e downloads.
