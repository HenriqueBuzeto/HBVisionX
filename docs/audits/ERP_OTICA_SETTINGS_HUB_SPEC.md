# ERP ÓticaSaaS - Settings Hub Specification (Hub de Configurações)

Este documento especifica a interface e parametrização lógica das configurações de Ordens de Serviço (OS) e emissão de carnês/recibos no **Settings Hub** do **ÓticaSaaS**.

---

## 1. Parâmetros de Ordem de Serviço & Produção Ótica

Esta aba permite configurar o fluxo de confecção, inspeção e expedição de lentes e armações.

```
+---------------------------------------------------------------------------------+
|                       ABA: PRODUÇÃO ÓTICA & ORDENS DE SERVIÇO                   |
+---------------------------------------------------------------------------------+
|  Laboratório Padrão: [ Select: Zeiss Lab / Hoya Lab / Outro ]                   |
|  Prazo Padrão de Montagem:  [ 5 ] dias úteis                                    |
|  Exigir Conferência de Grau (Lensômetro) antes da entrega?  [x] Sim  [ ] Não   |
|  Permitir entrega de óculos sem liquidação total do financeiro? [ ] Sim  [x] Não |
|                                                                                 |
|  Modelo de Impressão da OS:  [ ] Térmico 80mm  [x] Folha A4                     |
|  Vias Impressas da OS:       [ Select: 2 Vias (1 Loja / 1 Laboratório) ]        |
|  Garantia Padrão das Peças:  [ 12 ] meses                                       |
|  Mensagem Customizada de Rodapé da OS:                                          |
|  [ "Confira suas lentes no ato da entrega. Trocas em até 7 dias úteis."  ]     |
+---------------------------------------------------------------------------------+
```

### 1.1. Regras de Negócio Associadas:
*   `Block_Delivery_Without_Payment` (Boolean): Se ativo, o fluxo de retirada da OS verifica se há parcelas de entrada pendentes ou se a venda está totalmente liquidada, impedindo a entrega caso o cliente possua débitos vencidos.
*   `Required_Lensometer_Check` (Boolean): Exige que a OS passe pelo status `aguardando_conferencia` e receba o registro da matrícula do Conferente Técnico para transicionar para o status `pronto_retirada`.

---

## 2. Parâmetros de Carnês e Recibos (Crediário Próprio)

A ótica de balcão necessita imprimir carnês de crediário próprio diretamente na impressora térmica da gaveta ou A4.

### 2.1. Configurações de Layout e Vias:
*   `Ticket_Layout`: `thermal_80mm` (Layout de carnezinho de balcão compactado), `thermal_58mm`, `a4_duplo` (duas folhas por página A4 para recortar).
*   `Carnet_Number_Of_Copies` (Integer): Quantidade de vias a serem emitidas (via cliente e via arquivo).

### 2.2. Regras de Encargos Automáticos:
*   `Apply_Late_Fees` (Boolean): Ativa a aplicação de juros de mora e multa.
*   `Late_Fee_Interest_Rate` (Decimal): Percentual de juros ao dia (ex: 0.33%).
*   `Late_Fee_Fine` (Decimal): Multa única por atraso (ex: 2.00%).
*   `Delay_Warning_Message` (Text): Mensagem automática impressa na base do carnê (ex: `Atenção: Parcelas em atraso sujeitam o CPF do titular a restrições de crédito.`).

---

## 3. Diretrizes de UI/UX e Multitenancy
*   **Tenant/Branch Isolation**: Todas as configurações são salvas na tabela `TenantSettings` e `BranchSettings`, permitindo que filiais diferentes do mesmo grupo tenham prazos de laboratórios ou impressoras de marcas distintas.
*   **Identidade Visual**: As telas de configurações devem usar cards sem bordas pretas, utilizando a paleta de cores primárias padrão (HSL) com suporte automático ao modo escuro sem fundos off-white.
