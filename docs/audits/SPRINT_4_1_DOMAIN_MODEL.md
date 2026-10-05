# Modelo de Domínio — Sprint 4.1A (Customer Experience)

Este documento define as alterações no modelo de domínio e as regras de transformação de dados para a área de rastreamento público do cliente.

---

## 1. Extensões do Domínio

### Entidade `OpticalWorkOrder`
* **Nova Propriedade**:
  * `TrackingCode` (string) — Token público exclusivo, não sequencial, no formato amigável `OR-{Ano}-{Random8Chars}` (ex: `OR-2026-X8Y7W2Z9`).
* **Mapeamento de Banco de Dados**:
  * Criar índice único global na coluna `tracking_code`.

---

## 2. DTOs de Visualização Pública (Public DTOs)

Para garantir o isolamento, as respostas públicas utilizarão DTOs mapeados especificamente para esconder dados sensíveis.

### `PublicWorkOrderDto`
* `TrackingCode` (string)
* `Status` (string) — Status traduzido legível (ex. "Pronto para Retirada")
* `PromisedDate` (DateTime?)
* `CustomerName` (string) — Nome do cliente mascarado (ex: "Henrique B." ou "Maria S.")
* `Items` (List<PublicWorkOrderItemDto>)
* `Timeline` (List<PublicTimelineEventDto>)
* `BranchName` (string) — Nome amigável da filial de atendimento

### `PublicWorkOrderItemDto`
* `Description` (string)
* `Quantity` (decimal)

### `PublicTimelineEventDto`
* `Date` (DateTimeOffset)
* `Message` (string) — Descrição traduzida amigável

---

## 3. Tradução de Timeline Operacional (CustomerTimelineService na Application)

Os eventos internos de timeline são convertidos pelo `CustomerTimelineService` (camada Application) utilizando a seguinte matriz:

| Evento Técnico | Tradução Amigável ao Cliente |
| :--- | :--- |
| `draft` | "Pedido registrado na loja." |
| `awaiting_approval` | "Aguardando confirmação do pagamento." |
| `awaiting_lab` / `sent_to_lab` | "Seu pedido foi enviado ao laboratório de lentes." |
| `in_production` | "Lentes em produção no laboratório." |
| `received_from_lab` / `ready_for_assembly` | "Lentes recebidas, armação em fase de montagem." |
| `assembled` / `quality_check` | "Seu óculos foi montado e está em controle de qualidade." |
| `ready_for_delivery` | "Seu óculos está pronto para retirada na loja! 🎉" |
| `delivered` | "Pedido retirado com sucesso. Obrigado pela preferência! 👓" |
| `cancelled` | "Pedido cancelado." |
| Outros / Desconhecidos | "Seu pedido está em processamento." |
