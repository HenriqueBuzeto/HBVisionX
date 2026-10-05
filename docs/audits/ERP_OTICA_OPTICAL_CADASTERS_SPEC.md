# ERP ÓticaSaaS - Optical Specialized Cadastres & OS (Especificação Técnica Ótica)

Este documento especifica a modelagem relacional, fluxos operacionais e regras de negócio para os cadastros técnicos óticos e o ciclo de vida das Ordens de Serviço (OS).

---

## 1. Ordem de Serviço (OS) como Módulo Central

Diferente de um varejo comum, a venda em uma ótica inicia um processo produtivo e logístico complexo. A Ordem de Serviço é a entidade central que orquestra a fabricação e a entrega dos óculos de grau do cliente.

```mermaid
stateDiagram-v2
    [*] --> Orçamento
    Orçamento --> Venda_Confirmada : Finalização do PDV
    Venda_Confirmada --> Aguardando_Laboratorio : Aguarda Envio
    Aguardando_Laboratorio --> Enviado_Laboratorio : Enviado
    Enviado_Laboratorio --> Em_Montagem : Lente Entregue
    Em_Montagem --> Aguardando_Conferencia : Pronto na bancada
    Aguardando_Conferencia --> Pronto_Retirada : Aprovado no Lensômetro
    Aguardando_Conferencia --> Retrabalho : Reprovado
    Retrabalho --> Enviado_Laboratorio : Reenvio
    Pronto_Retirada --> Entregue : Retirada pelo Cliente
    Venda_Confirmada --> Cancelado : Estorno de Venda
```

---

## 2. Modelagem Relacional do Módulo de Ordem de Serviço

Todas as tabelas contêm obrigatoriamente as propriedades de isolamento multi-tenant: `TenantId` e `BranchId`.

### 2.1. Entidade `OpticalOrderService` (Tabela: `optical_order_services`)
*   `Id` (Guid, PK)
*   `SaleId` (Guid, FK para `Sale`) - Venda associada
*   `CustomerId` (Guid, FK para `Customer`)
*   `DoctorId` (Guid, FK para `Doctor`)
*   `ServiceNumber` (Varchar) - Número identificador único visível
*   `Status` (Varchar) - Estado atual da OS
*   `Notes` (Text)
*   `CreatedAt` (DateTimeOffset)
*   `CreatedBy` (Guid, FK)

### 2.2. Entidade `OpticalOrderItem` (Tabela: `optical_order_items`)
*   `Id` (Guid, PK)
*   `OrderServiceId` (Guid, FK para `OpticalOrderService`)
*   `ProductId` (Guid, FK para `Product`) - Armação, Lente ou Acessório
*   `Quantity` (Integer)
*   `UnitPrice` (Decimal)

### 2.3. Entidade `OpticalMeasurements` (Tabela: `optical_measurements`)
Armazena os parâmetros refrativos e medidas pupilares essenciais para montagem.
*   `Id` (Guid, PK)
*   `OrderServiceId` (Guid, FK para `OpticalOrderService`)
*   **Olho Direito (OD)**:
    *   `OdSpherical` (Decimal) - Grau Esférico
    *   `OdCylinder` (Decimal) - Grau Cilíndrico
    *   `OdAxis` (Integer) - Eixo (0 a 180)
    *   `OdAddition` (Decimal) - Adição
    *   `OdDnp` (Decimal) - Distância Nasopupilar (DNP)
    *   `OdHeight` (Decimal) - Altura de montagem
*   **Olho Esquerdo (OE)**:
    *   `OeSpherical` (Decimal)
    *   `OeCylinder` (Decimal)
    *   `OeAxis` (Integer)
    *   `OeAddition` (Decimal)
    *   `OeDnp` (Decimal)
    *   `OeHeight` (Decimal)

### 2.4. Entidade `OpticalLabOrder` (Tabela: `optical_lab_orders`)
Orquestra o envio da lente para fabricação no laboratório ótico externo.
*   `Id` (Guid, PK)
*   `OrderServiceId` (Guid, FK para `OpticalOrderService`)
*   `LaboratoryId` (Guid, FK para `Laboratory`)
*   `SentAt` (DateTimeOffset)
*   `ExpectedDeliveryDate` (DateOnly)
*   `ReceivedAt` (DateTimeOffset, Nullable)
*   `LabNotes` (Text)

### 2.5. Entidade `OpticalOrderStatusHistory` (Tabela: `optical_order_status_history`)
*   `Id` (Guid, PK)
*   `OrderServiceId` (Guid, FK)
*   `Status` (Varchar) - Novo status assumido
*   `ChangedAt` (DateTimeOffset)
*   `ChangedBy` (Guid, FK) - Usuário que efetuou a alteração
*   `Reason` (Text) - Exigido em caso de retrabalho ou cancelamento

### 2.6. Entidade `OpticalDelivery` (Tabela: `optical_deliveries`)
Registra a entrega física dos óculos ao cliente.
*   `Id` (Guid, PK)
*   `OrderServiceId` (Guid, FK)
*   `DeliveredAt` (DateTimeOffset)
*   `RecipientName` (Varchar) - Quem retirou (Cliente ou dependente)
*   `SignatureAttachmentId` (Guid, Nullable) - Foto/Assinatura digitalizada da entrega

---

## 3. Cadastros Técnicos Avançados

### 3.1. Cadastro de Armações (`Product`)
Campos obrigatórios adicionados ao cadastro de armações:
*   `FrameSize` (Varchar): Tamanho da armação no padrão técnico internacional (ex: `52-18-145`, onde 52mm é o aro da lente, 18mm a ponte nasal e 145mm a haste).
*   `FrameMaterial` (Varchar): Acetato, Metal, Titânio, TR90.
*   `FrameType`: `aro_fechado`, `tres_pecas` (balgriff), `fio_nylon`.

### 3.2. Cadastro de Lentes (`Product`)
Campos obrigatórios adicionados ao cadastro de lentes oftálmicas:
*   `RefractiveIndex` (Decimal): Ex: 1.56, 1.67, 1.74 (quanto maior, mais fina a lente).
*   `LensMaterial`: Resina, Policarbonato, Trivex, Cristal.
*   `RefractiveRange` (JSON): Limites de grau suportados por este preço (ex: Esférico -6.00 a +4.00, Cilíndrico até -2.00).
*   `AntiGlare` (Boolean) | `Photosensitive` (Boolean) | `Polarized` (Boolean).
*   `LaboratoryPrices` (Relacionamento): Custo de tabela acordado com cada laboratório de montagem parceiro.
