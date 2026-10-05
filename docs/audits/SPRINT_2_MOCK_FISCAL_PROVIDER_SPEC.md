# Sprint 2.0 - Mock Fiscal Provider Specification

This specification defines the contract for the fiscal integration layer and its mock implementation. This ensures all sales, cancelations, and contingency flows work under strict business definitions without any real SEFAZ connections.

---

## 1. The `IFiscalProvider` Interface

The code contract is defined in C# to support interchangeable provider implementations:

```csharp
namespace OticaSaas.Domain.Common;

public interface IFiscalProvider
{
    Task<FiscalResponse> GenerateDocumentAsync(Guid saleId, CancellationToken cancellationToken);
    Task<TransmissionResponse> TransmitAsync(Guid documentId, CancellationToken cancellationToken);
    Task<CancellationResponse> CancelAsync(Guid documentId, string reason, Guid authorizedById, CancellationToken cancellationToken);
    Task<FiscalStatusResponse> GetStatusAsync(Guid documentId, CancellationToken cancellationToken);
    Task<string> GenerateXmlAsync(Guid documentId, CancellationToken cancellationToken);
    Task<byte[]> GenerateDanfeAsync(Guid documentId, CancellationToken cancellationToken);
}
```

---

## 2. The `MockFiscalProvider` Implementation

The simulated provider implements `IFiscalProvider` and supports configurable operational states per tenant/branch to test system resilience.

### Configuration Options
The behavior is dictated by configuration settings loaded at runtime:

- **`AlwaysAuthorize`**: Directly returns `authorized_simulated` status with generated mock keys and protocols.
- **`AlwaysReject`**: Always returns `rejected_simulated` with a random, structured tax rejection code (e.g. Code 539: Duplicidade de NFC-e).
- **`ForceContingency`**: Forces transmission timeouts to trigger the offline contingency queue.
- **`IntermittentInstability`**: Introduces a 50% random failure rate, alternating between timeouts and successful authorizations to stress-test the worker queue.
- **`RandomDelay`**: Simulates a delay between 1 to 5 seconds before responding.

---

## 3. The 30-Second Transmission UI/UX

To mimic real-world SEFAZ authorization delay without locking database transactions, the following flow is enforced:

### Backend Non-Blocking Pattern
1. When a sale finishes, the API saves the transaction and returns a response containing the generated `FiscalDocument` ID with status `generated_simulated`. The database transaction commits immediately.
2. Under no circumstances does the backend database connection hold locks or block during the 30-second simulation period.

### Client-Side Visual Showbox
The frontend interceptor blocks the UI and renders a beautiful, animated modal with the following text and stages:

**Modal Header**: `"Simulando transmissão de Documento Fiscal..."`
**Disclaimer**: `"Ambiente de Simulação - Sem Validade Fiscal"`

**Visual Progress Milestones**:
- **0s - 5s**: `[x] Validando dados da venda em ambiente simulado`
- **5s - 12s**: `[x] Gerando XML do documento simulado`
- **12s - 20s**: `[x] Assinando documento digitalmente (Simulação)`
- **20s - 30s**: `[ ] Transmitindo em ambiente simulado e aguardando retorno`

### Timeout / Contingency Fallback
- If the Mock Provider is configured as stable:
  - At **30s**, the screen updates to `"Autorizado em Ambiente Simulado"` (avoiding any text stating "Autorizado pela SEFAZ" or "NFC-e autorizada") and displays the print layout.
- If the Mock Provider returns timeout or is configured as instable:
  - At **30s**, the screen transitions to:
    > **Ambiente Simulado Instável**
    > O documento foi salvo em contingência simulada (`contingency_pending`). A venda foi concluída com sucesso. O sistema retransmitirá a nota em background.
  - The UI closes and returns the operator to the checkout dashboard.
