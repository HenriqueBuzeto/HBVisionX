# Relatório de Implementação e Homologação Técnica — Sprint 4.0A

## Workflow de OS e Laboratório (Máquina de Estados & SLA)

Este documento apresenta a especificação técnica e o resultado da validação dos requisitos desenvolvidos durante a Sprint 4.0A, focados na especialização da Ordem de Serviço (`OpticalWorkOrder`) com máquina de estados, SLA integrado e timeline operacional rica.

---

## 1. Escopo e Requisitos Entregues

### 1.1 Máquina de Estados Estrita
Implementamos o fluxo operacional e de transições de status da OS de acordo com as seguintes regras de negócio no domínio:
* **Status**: `draft`, `awaiting_approval`, `awaiting_lab`, `sent_to_lab`, `in_production`, `received_from_lab`, `ready_for_assembly`, `assembled`, `quality_check`, `ready_for_delivery`, `delivered`, `cancelled`.
* **Regras de Transição**: Bloqueio estrito de qualquer transição fora do fluxo estipulado (ex: `draft` -> `in_production` é rejeitado, enquanto `draft` -> `awaiting_approval` é permitido).

### 1.2 Timeline Operacional Separada (`OpticalWorkOrderTimeline`)
* **Tabela Dedicada**: Separamos o histórico técnico de transições (`OpticalWorkOrderStatusHistory`) da timeline de eventos amigável para o usuário final (`OpticalWorkOrderTimeline`).
* **Metadados Ricos**: A timeline agora suporta os campos `BranchId`, `EventType` (como `status_changed`, `lab_sent`, `lab_received`, `quality_check`), `PreviousStatus`, `NewStatus`, `Description` e `MetadataJson` para flexibilidade de integrações futuras (ex: payloads de WhatsApp, logs detalhados, CRM).

### 1.3 Mapeamento de SLA de Laboratório
* **Mapeamento Plano**: Armazenamos as métricas de controle de SLA diretamente na entidade `OpticalWorkOrder` para facilidade de visualização de painéis e relatórios:
  * `SentToLabAt`: Registrado no momento do envio (`awaiting_lab` -> `sent_to_lab`).
  * `ReceivedFromLabAt`: Registrado no retorno do laboratório (`in_production` -> `received_from_lab`).
  * `ExpectedDeliveryDate`: Calculado automaticamente somando a data de envio (`SentToLabAt`) com a quantidade de dias de prazo padrão do laboratório (`Laboratory.DefaultDeadlineDays`).
  * `PromisedDate`: Data combinada/prometida pelo laboratório.
  * `ActualDeliveryDate`: Registrado no momento da entrega final (`ready_for_delivery` -> `delivered`).

### 1.4 Governança de Laboratórios
* **Tenant & Branch Scoping**: Os laboratórios parceiros em `Laboratory` possuem `TenantId` obrigatório (isolamento) e `BranchId` opcional. Se o `BranchId` for nulo, o laboratório é compartilhado com todas as filiais do tenant. Se preenchido, é restrito àquela filial, validado estritamente no envio da OS.

---

## 2. Cobertura de Testes Automatizados

A classe `Sprint40ATests.cs` cobre todos os cenários operacionais fundamentais da entrega:

1. **`ChangeStatus_RejectsInvalidTransition`**: Valida a conformidade da máquina de estados do domínio.
2. **`SendToLab_StartsSla`**: Garante o cálculo e preenchimento das datas de início do SLA e previsão de entrega baseado no `DefaultDeadlineDays` do laboratório.
3. **`ReceiveFromLab_StopsPartialSla`**: Valida a interrupção/conclusão da etapa laboratorial no SLA.
4. **`WorkOrderTimeline_RegistersEveryTransition`**: Confirma a criação automática de histórico técnico e registros ricos na timeline na criação e na transição de status.
5. **`WorkOrder_RequiresTenantIsolation`**: Garante que o ecossistema multi-tenant proteja os dados e impeça transições cruzadas entre tenants diferentes.

### Resultado dos Testes:
* **Testes na Suite**: 5 executados e 5 aprovados com sucesso.
* **Status geral do build**: Verde.
* **Mapeamentos no Banco**: Migração executada com sucesso.
