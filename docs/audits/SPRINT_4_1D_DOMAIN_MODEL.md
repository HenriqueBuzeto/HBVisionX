# Modelo de Domínio — Sprint 4.1D (Customer Mobile Experience)

Este documento define as entidades de domínio necessárias para viabilizar agendamentos, registros de push e interação de suporte no portal móvel do cliente.

---

## 1. Novas Entidades

### `CustomerAppointment`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `BranchId` (Guid)
* `DoctorId` (Guid?)
* `AppointmentType` (string) // exam, glasses_adjustment, checkup
* `ScheduledAt` (DateTimeOffset)
* `Status` (string) // scheduled, confirmed, cancelled, completed
* `Notes` (string?)
* `CreatedAt` (DateTimeOffset)

### `PushSubscription`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerPortalAccountId` (Guid)
* `Endpoint` (string)
* `P256dh` (string)
* `Auth` (string)
* `IsActive` (bool)
* `CreatedAt` (DateTimeOffset)

### `CustomerSupportMessage`
* `Id` (Guid)
* `TenantId` (Guid)
* `CustomerId` (Guid)
* `Sender` (string) // customer, staff
* `MessageText` (string)
* `ReadAt` (DateTimeOffset?)
* `CreatedAt` (DateTimeOffset)
