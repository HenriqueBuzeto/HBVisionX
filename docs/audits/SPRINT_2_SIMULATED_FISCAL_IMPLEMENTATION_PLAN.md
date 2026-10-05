# Sprint 2.0 - Simulated Fiscal PDV Implementation Plan

This document details the architecture and implementation plan for the **Simulated Fiscal PDV** module of ÓticaSaaS. It establishes the structural foundation for fiscal behaviors, printed templates, and background queue workers without conducting any real SEFAZ, certificate, or Focus NFe transmissions.

---

## 1. High-Level Architecture

The simulated fiscal architecture guarantees that the system behaves identically to a production-ready fiscal system, while remaining isolated from real external services. It separates the business logic of sale completion from the fiscal provider and the document rendering engine.

```mermaid
sequenceDiagram
    autonumber
    actor Operator as Operator / Client UI
    participant API as Sales API Controller
    participant MProvider as MockFiscalProvider
    participant DB as AppDbContext (PostgreSQL)
    participant Worker as ContingencyWorker (5 min)

    Operator->>API: POST /api/sales (Finish Sale with cashSessionId)
    Note over API: Exige caixa aberto (Sprint 1)
    API->>DB: Save Sale & Create Document (Status: generated_simulated)
    Note over API: O documento NUNCA fica preso em status de transmissão pendente no banco.
    API->>MProvider: GenerateDocumentAsync & TransmitAsync (Simulated)
    
    alt Success Case (Authorize Simulado)
        MProvider-->>API: Return Status: authorized_simulated (Protocol, Key)
        API->>DB: Update FiscalDocument (authorized_simulated)
        API-->>Operator: Response HTTP 200 (Success, Auth Details)
        Note over Operator: UI displays authorized_simulated & opens print view
    else Instability / Delay > 30s Case (Contingency)
        MProvider-->>API: Return Timeout / ForceContingency
        API->>DB: Update status to contingency_pending
        API-->>Operator: Response HTTP 200 (Contingency warning)
        Note over Operator: UI displays "Salvo em Contingência Simulação"
    end
    
    loop Every 5 Minutes
        Worker->>DB: Fetch contingency_pending documents with Lock (SELECT FOR UPDATE)
        Worker->>MProvider: Retry TransmitAsync (Simulated)
        alt Retry Success
            Worker->>DB: Update to authorized_simulated & log event
        end
    end
```

---

## 2. Core Constraints & Disclaimers

To protect the software developer and store operators from legal liability and compliance violations, the following rules apply:

1. **Simulated Identity**: Every database record, API response, UI text, and printed receipt relating to simulated fiscal operations **must** explicitly state that they are simulated and contain no tax validity.
2. **Naming Conventions**:
   - **Database Statuses**: `generated_simulated`, `authorized_simulated`, `contingency_pending`, `rejected_simulated`, `cancelled_simulated`.
   - **Frontend UI Visual Statuses**: `transmitting_visual`, `waiting_visual`, `completed_visual`.
   - **Wording Disclaimers**: `"Documento Fiscal Simulado - Sem Validade Fiscal"`, `"Chave Simulada"`, `"Ambiente Simulado"`, `"Protocolo Simulado"`.
   - **Forbidden Wording**: Under no circumstances should text like `"Autorizado pela SEFAZ"`, `"NFC-e autorizada"`, or `"Protocolo SEFAZ"` be displayed.
3. **No Database Blocking**: The 30-second visual transmission delay is handled entirely in the client-side UI/UX. The backend executes asynchronously or responds quickly to prevent holding active transactions, connection pools, or database row-locks.

---

## 3. Sprint 2.1 Implementation Scope

The implementation scope of the upcoming Sprint 2.1 is strictly restricted to core PDV and print flows to ensure stability:

### 3.1 In-Scope (Core Implementation)
- `MockFiscalProvider` implementing `IFiscalProvider`.
- Database schemas for `FiscalDocument` and `FiscalTransmissionLog`.
- Sale completion validation requiring open cash session.
- Document status transitions (`generated_simulated` -> `authorized_simulated` or `contingency_pending`).
- Background worker for simulated contingency retries every 5 minutes.
- Printing templates: Non-fiscal receipt, simulated NFC-e, second via, cancelation receipt, contingency receipt.
- Sales Maintenance UI (list sales, preview XML, reprint, cancel sale total).

### 3.2 Out-of-Scope (Future Sprints / Sprint 2.2+)
- Partial cancelations (Sprint 2.1 will support total cancelations only).
- Advanced optical orders or budget layouts.
- Advanced carnet generation.
- Real transmission, certificate loading, Focus NFe, or ACBr provider configurations.
