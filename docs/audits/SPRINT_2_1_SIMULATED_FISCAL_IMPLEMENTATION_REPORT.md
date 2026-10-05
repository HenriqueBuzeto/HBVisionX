# Report - Sprint 2.1: Simulated Fiscal PDV & Document Templates Implementation

This report details the execution and achievements of Sprint 2.1. All technical designs, rules, and structures mapped out in the implementation plan have been completed and verified.

## Compliance Checklist

### 1. Fiscal Disclaimer Compliance
- [x] All issued documents and layouts carry the mandatory warning: `"Documento Fiscal Simulado - Sem Validade Fiscal"`.
- [x] No templates contain the phrase `"Autorizado pela SEFAZ"`.
- [x] Access keys, protocols, and environments are marked as `"SIMULADO"` or `"HOMOLOGACAO"`.

### 2. Provider Isolation
- [x] No Focus NFe, ACBr, SEFAZ, digital certificates, or XML signing packages were integrated.
- [x] Provider resolver delegates to `MockFiscalProvider` on fake provider type, isolating domain boundaries for future Sprint 2.2 real providers.

### 3. Business Rule Validation
- [x] **Timeframe restriction**: Cancelations are rejected if `DateTimeOffset.UtcNow - AuthorizedAt > 30 minutes`.
- [x] **Receivables isolation**: Venda cancelation throws `InvalidOperationException` if any associated installment has `PaidAmount > 0` or status `paid`/`partially_paid`.
- [x] **Contingency status isolation**: Sales on status `contingency_pending` cannot be canceled until completed or rejected by worker retransmission.

### 4. Background Processor Performance
- [x] Database locking uses `FOR UPDATE SKIP LOCKED` on `contingency_pending` entries to enable scaling worker processes without row collision.
- [x] Retries calculate exponential backoff delay based on `5 * Math.Pow(2, TransmissionAttempts - 1)` minutes.

---

## Technical File Mapping

- **Interface & Provider**:
  - [IFiscalProvider.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Fiscal/IFiscalProvider.cs)
  - [MockFiscalProvider.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Fiscal/MockFiscalProvider.cs)
  - [FiscalProviderResolver.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Fiscal/FiscalProviderResolver.cs)
- **Application Services**:
  - [FiscalDocumentService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/FiscalDocumentService.cs)
  - [SaleFinalizationService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/SaleFinalizationService.cs)
  - [SaleCancellationService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/SaleCancellationService.cs)
  - [SalesMaintenanceService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/SalesMaintenanceService.cs)
- **Background Worker**:
  - [SimulatedContingencyWorker.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Workers/SimulatedContingencyWorker.cs)
- **Templates & Renderers**:
  - [DocumentTemplateService.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/DocumentTemplateService.cs)
  - [HtmlDocumentRenderer.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/HtmlDocumentRenderer.cs)
  - [EscPosDocumentRenderer.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Services/EscPosDocumentRenderer.cs)
- **Handlers Refactored**:
  - [CompleteSaleCommandHandler.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Modules/Sales/Handlers/CompleteSaleCommandHandler.cs)
  - [CancelSaleCommandHandler.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Application/Modules/Sales/Handlers/CancelSaleCommandHandler.cs)
- **Integration Tests**:
  - [SimulatedFiscalSprint2Tests.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/SimulatedFiscalSprint2Tests.cs)
