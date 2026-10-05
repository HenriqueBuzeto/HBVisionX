# Plano de Evolução — Sprint 4.1C (Comunicação Omnichannel)

Este documento define o plano conceitual e de arquitetura para o motor de comunicações e jornadas automáticas (Omnichannel) do OticaSaas.

---

## 1. Escopo e Objetivos (Sprint 4.1C)

* **Objetivo Geral**: Centralizar e automatizar todo envio de mensagens para o cliente final.
* **Bounded Context Desacoplado**: As comunicações residirão sob `Customer Communication Context`, processando eventos gerados por outros contextos de forma assíncrona/decoupada.

---

## 2. Fluxo e Orquestração

```mermaid
sequenceDiagram
    participant ERP as Bounded Contexts (ERP/CRM/Portal)
    participant Orchestrator as CommunicationOrchestrator
    participant Preferences as Preferences & Consent Check
    participant Queue as Outbox Queue (CommunicationMessage)
    participant Provider as Providers (Evolution/SMTP/Twilio)

    ERP->>Orchestrator: Publish Event (e.g. WorkOrderReadyForDelivery)
    Orchestrator->>Preferences: Check LGPD & Quiet Hours
    Preferences-->>Orchestrator: Authorized (Channels: WhatsApp/Sms/Email)
    Orchestrator->>Queue: Enqueue Message (Status: pending / scheduled)
    Queue->>Provider: Send Message
    Provider-->>Queue: Callback / Status Update (sent / delivered / failed)
```

---

## 3. Canais e Provedores

1. **WhatsApp**: Evolution API.
2. **E-mail**: SMTP / Resend.
3. **SMS**: Twilio / Asaas.
