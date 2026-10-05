# Relatório de Implementação e Homologação Técnica — Sprint 4.0B

## Montagem, Consumo de Componentes e Produção

Este documento apresenta a especificação técnica e o resultado da validação dos requisitos desenvolvidos durante a Sprint 4.0B, integrando as transições de status da OS (`OpticalWorkOrder`) ao controle de saldos físicos e reservados, consumo atômico de componentes e produção de óculos acabados.

---

## 1. Escopo e Requisitos Entregues

### 1.1 Produto Final Montado Exclusivo por OS
* **Produção Automatizada**: Na conclusão da montagem (`ready_for_assembly` -> `assembled`), o sistema gera automaticamente um novo produto exclusivo de tipo `assembled_glasses`.
  * Nome do Produto: `"Óculos Montado - OS {wo.Id}"`
  * SKU do Produto: `"OS-{wo.Id.ToString()[..8].ToUpper()}-MONTADO"`
* **Rastreabilidade**: Adicionadas as propriedades `AssembledProductId` (Guid?) e `AssembledAt` (DateTimeOffset?) na entidade `OpticalWorkOrder` para vincular o produto acabado gerado.
* **Idempotência**: A transição para montagem verifica se já existe o `AssembledProductId` vinculado, bloqueando novas execuções indesejadas.

### 1.2 Controle e Reserva de Componentes
* **Reserva de Estoque (`sent_to_lab`)**: Na transição `awaiting_lab` -> `sent_to_lab`, o sistema realiza um lock transacional nos saldos de estoque (`StockBalance`) de cada item associado na OS.
  * Valida se a quantidade disponível (`PhysicalQty - ReservedQty`) é suficiente. Se insuficiente, a transição é **bloqueada** com `400 Bad Request`, orientando o operador a manter a OS em `awaiting_lab` ou transicioná-la para `awaiting_components` (transição manual).
  * Se suficiente, incrementa o `ReservedQty` e gera um `StockMovement` do tipo `reservation`.
* **Liberação de Reserva (`cancelled`)**: Se a OS for cancelada antes da montagem final (ou seja, quando o status é anterior a `assembled`), as quantidades em `ReservedQty` são automaticamente devolvidas/descontadas do estoque reservado, gerando um `StockMovement` do tipo `unreservation`.
* **Bloqueio Pós-Montagem**: Para resguardar a integridade financeira e de auditoria, qualquer transição para `cancelled` a partir do status `assembled` em diante é estritamente bloqueada nesta sprint.

### 1.3 Consumo e Produção na Montagem (`assembled`)
* **Consumo**: Ao concluir a montagem, o estoque físico é baixado. Decrementa `PhysicalQty` e `ReservedQty` dos componentes no `StockBalance` da filial. Gera `StockMovement` do tipo `assembly_consumption`.
* **Produção**: Incrementa o `PhysicalQty` (+1) no `StockBalance` do produto final `assembled_glasses` recém-gerado. Gera `StockMovement` do tipo `assembly_production`.

---

## 2. Cobertura de Testes Automatizados

Criamos a suíte de testes xUnit em [Sprint40BTests.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/Sprint40BTests.cs) cobrindo as 15 regras obrigatórias estipuladas:

1. **`AssembleOrder_ConsumesStockAtomically`**: Valida a baixa física e de reserva de componentes.
2. **`AssembleOrder_RollsBack_WhenStockInsufficient`**: Garante rollback se o saldo disponível for insuficiente para montagem.
3. **`AssembleOrder_CreatesFinishedProductMovement`**: Valida criação de produto montado com SKU no formato correto e movimento de produção.
4. **`Assembly_RequiresReservedComponents`**: Garante que o processo de montagem requer reserva prévia ativa.
5. **`ConcurrentAssembly_OnlyAllowsSingleExecution`**: Valida que a transição de montagem é idempotente e não pode ser executada em paralelo na mesma OS.
6. **`Assembly_RegistersAuditTimelineAndStockMovements`**: Verifica que todo o histórico e movimentos de estoque são gravados.
7. **`Assembly_RequiresTenantIsolation`**: Garante segurança de dados e isolamento entre inquilinos.
8. **`Assembly_CannotRunTwice`**: Revalida a idempotência da transição.
9. **`ReserveComponents_Blocks_WhenAvailableStockInsufficient`**: Garante o bloqueio de envio para laboratório se não houver saldo físico livre.
10. **`ReserveComponents_IncrementsReservedQty_WithoutChangingPhysicalQty`**: Valida que a reserva apenas eleva a quantidade reservada.
11. **`CancelBeforeAssembly_ReleasesReservedQty`**: Garante que o cancelamento de OS pré-montagem devolve a reserva.
12. **`CancelAfterAssembly_IsBlocked`**: Valida o bloqueio estrito de cancelamento pós-montagem.
13. **`Assembly_Blocks_WhenNoReservationExists`**: Bloqueia se os itens não tiverem reserva.
14. **`Assembly_CreatesUniqueAssembledProduct_PerWorkOrder`**: Garante produto exclusivo.
15. **`Assembly_DoesNotRunTwice_WhenAlreadyAssembled`**: Impede dupla criação.

### Resultado dos Testes:
* **Testes na Suite**: 15 executados e 15 aprovados com sucesso.
* **Status geral do build**: Verde.
* **Total de Testes da Solução**: 101 testes passando.
