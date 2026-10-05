# ERP ÓticaSaaS - Cash Management & Closing Specification (Fechamento de Caixa)

Este documento especifica a rotina de fechamento cego de caixa e conciliação financeira do **ÓticaSaaS**, separando a gestão física do numerário das conciliações eletrônicas.

---

## 1. Separação de Conceitos: Caixa Físico vs. Meios Eletrônicos

A operação de uma ótica lida com dinheiro em espécie (moedas e cédulas na gaveta) e transações digitais (Pix, cartões de crédito/débito intermediados por adquirentes e crediário próprio). O sistema deve segregar esses saldos no momento do fechamento.

### 1.1. Saldo Físico de Gaveta (Dinheiro)
Representa o montante tangível de moedas e cédulas sob a custódia do operador do caixa. Apenas transações em espécie afetam este saldo.
*   *Fórmula do Saldo Físico Esperado*:
$$\text{Saldo Físico Esperado} = \text{Saldo Inicial (Gaveta)} + \text{Vendas em Dinheiro} + \text{Recebimentos em Dinheiro} + \text{Suprimentos} - \text{Sangrias} - \text{Estornos em Dinheiro}$$

### 1.2. Resumo Financeiro Eletrônico (Pix e Cartões)
Transações eletrônicas entram diretamente nas contas bancárias da empresa ou passam por adquirentes de cartão. Não há movimentação física de cédulas na loja.
*   *Movimentação Financeira*: Pix, crédito e débito geram lançamentos contábeis tipo `electronic` na tabela `CashMovement` vinculada à `CashSession`. Estes registros não somam ao saldo de cédulas na gaveta, mas são listados de forma separada no relatório consolidado.
*   *Fórmula do Saldo Eletrônico Esperado*:
$$\text{Saldo Eletrônico Esperado} = \text{Vendas Eletrônicas} + \text{Recebimentos Eletrônicos} - \text{Estornos Eletrônicos}$$

---

## 2. A Interface do Fechamento Cego de Caixa
Para evitar fraudes e coação, o operador do caixa realiza um **Fechamento Cego**, no qual ele declara os valores físicos e eletrônicos sem saber o saldo esperado calculado pelo sistema.

```
+-------------------------------------------------------------------------------+
|                      FECHAMENTO CEGO DE CAIXA - TERMINAL 01                   |
+-------------------------------------------------------------------------------+
|  1. DECLARAÇÃO DE DINHEIRO FÍSICO DE GAVETA                                   |
|  Cédulas Informadas: [ R$ ______ ]  |  Moedas Informadas: [ R$ ______ ]       |
|                                                                               |
|  2. DECLARAÇÃO DE CARTÕES E PIX (CONCILIAÇÃO)                                 |
|  Pix Declarado:       [ R$ ______ ] (Visualizar extrato no terminal)          |
|  Crédito Declarado:   [ R$ ______ ] (Somatório das filipetas de POS)          |
|  Débito Declarado:    [ R$ ______ ] (Somatório das filipetas de POS)          |
+-------------------------------------------------------------------------------+
|  [ CONCLUIR E COMPARAR COM O SISTEMA ]                                        |
+-------------------------------------------------------------------------------+
```

---

## 3. Fluxo de Conciliação e Aprovação de Divergências

Após o operador clicar em concluir, o sistema realiza a comparação de todos os meios de pagamento separadamente.

```mermaid
graph TD
    A[Operador Envia Declaração] --> B{Divergência de Dinheiro Físico?}
    B -- Sim --> C[Exige Justificativa Física + PIN do Gerente]
    B -- Não --> D{Divergência em Cartão/Pix?}
    D -- Sim --> E[Abre Tela de Conciliação de Comprovantes]
    D -- Não --> F[Fecha Caixa com Status Sucesso]
    C --> G[Fecha Caixa com Status Divergente]
    E --> G
```

### 3.1. Tratamento de Divergências Físicas:
*   Caso o dinheiro contado divirja do Saldo Físico Esperado (ex: quebra de troco), o sistema exige a digitação da justificativa e a autorização síncrona do Gerente através de credenciais. O status da sessão muda para `closed_divergent`.

### 3.2. Tratamento de Divergências Eletrônicas (Pix/Cartão):
*   Se o total declarado de Pix ou Cartão diferir do esperado, o sistema abre uma listagem contendo todas as vendas e recebimentos eletrônicos do dia. O operador pode marcar quais transações estão em desconformidade e anexar o comprovante da transação (upload de foto do POS).

---

## 4. Rastreabilidade, Idempotência e Multitenancy
*   Todos os registros criados em `CashSession` e `CashMovement` devem carregar obrigatoriamente:
    *   `TenantId` (Isolamento do SaaS)
    *   `BranchId` (Filial do caixa)
    *   `UserId` (Operador)
    *   `TerminalId` (Dispositivo físico)
    *   `CorrelationId` (Rastreabilidade de requisições HTTP)
*   **Idempotência**: O fechamento de caixa exige validação contra a tabela `IdempotencyRecord` para impedir múltiplos commits concorrentes.
*   **Audit Log**: Qualquer divergência aprovada dispara um registro na tabela `AuditEvent` contendo o payload comparativo (Esperado vs. Declarado) e o ID do gerente que autorizou.
