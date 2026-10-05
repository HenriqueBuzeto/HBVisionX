# ERP ÓticaSaaS - Fiscal Maintenance & Compliance (NFC-e e Regras Fiscais)

Este documento especifica a infraestrutura de controle fiscal para emissão, contingência e cancelamento de notas fiscais eletrônicas de venda ao consumidor (NFC-e), alinhada com as particularidades das Secretarias da Fazenda (SEFAZ) estaduais brasileiras.

---

## 1. Regras Fiscais de Cancelamento e Contingência por UF

A emissão de NFC-e exige conformidade imediata com a legislação tributária específica de cada Unidade Federativa (UF). O sistema deve parametrizar essas regras no banco de dados e aplicar validações no backend antes de despachar eventos para a SEFAZ.

### 1.1. Prazo Padrão de Cancelamento (NFC-e)
*   **Regra Padrão do Sistema**: Bloquear o cancelamento simples de NFC-e diretamente no PDV após **30 minutos** da sua autorização, exceto se parametrizado de forma diferente para uma UF específica.
*   **Condição Legal**: O cancelamento síncrono só é aceito pela SEFAZ caso a mercadoria não tenha saído do estabelecimento (trânsito de produtos óticos).

### 1.2. Cancelamento Extemporâneo e Alternativas por UF
Se a venda ultrapassar os 30 minutos regulamentares, o comportamento do sistema é determinado pelas regras fiscais da UF da Filial:
*   **procedimento_extemporaneo (ex: São Paulo via SIPET)**: Exibe a opção de solicitar cancelamento extemporâneo, registrando um processo administrativo com justificativa e exigência de assinatura do Gerente.
*   **denuncia_espontanea / devolucao (ex: Minas Gerais)**: O cancelamento extemporâneo simples de NFC-e é legalmente impossibilitado. O sistema bloqueia a ação e instrui o operador a executar o fluxo de:
    1.  *NF-e de Devolução de Entrada*: Emitida pela ótica para anular a saída física do estoque e o imposto debitado.
    2.  *Lançamento de Estorno Financeiro*: Reversão total no caixa e contas a receber.
    3.  *Auditoria Fiscal*: Registro sob a justificativa fiscal de devolução de venda.

---

## 2. Contingência Fiscal da NFC-e vs. SVC

A contingência para NFC-e difere conceitualmente da contingência para NF-e modelo 55 (que usa o SVC - SEFAZ Virtual de Contingência).

```mermaid
graph TD
    A[Venda Finalizada no PDV] --> B{Conexão SEFAZ Ativa?}
    B -- Sim --> C[Transmissão Normal tpEmis=1]
    B -- Não --> D[Contingência Offline Local tpEmis=9]
    D --> E[Gera XML assinado localmente]
    D --> F[Imprime NFC-e em 2 vias]
    D --> G[Grava na Fila de Transmissão Pendente]
    G --> H[Worker fiscal retransmite em até 24h]
```

### 2.1. Contingência Offline Local (tpEmis = 9)
*   Quando o sistema detecta timeout ou falha de conexão com a SEFAZ estadual, o PDV altera o tipo de emissão para **Contingência Offline (`tpEmis = 9`)**.
*   **Emissão local**: O XML da nota é gerado e assinado digitalmente usando o certificado digital da filial armazenado localmente.
*   **Impressão**: Imprime a NFC-e impressa em duas vias contendo a mensagem obrigatória de contingência. A venda é liberada no PDV.
*   **Worker de Transmissão**: A nota entra na fila pendente. O Worker em segundo plano (`FiscalJobs/Worker`) monitora a conexão e transmite o XML assinado no prazo legal limite de **24 horas**.

### 2.2. SVC (SEFAZ Virtual de Contingência)
*   **SVC-AN / SVC-RS**: São estruturas de servidores de contingência ativadas pelo próprio Fisco quando os servidores estaduais caem de forma programada.
*   *Nota*: Para NFC-e (modelo 65), a contingência regulamentar principal é a **Contingência Offline Local (tpEmis=9)**. O uso de SVC se aplica para notas de transferência entre filiais ou devoluções corporativas (NF-e modelo 55).

---

## 3. Segurança, Auditoria e Transação Atômica

Toda alteração de status fiscal (transmissão, cancelamento, inutilização) deve seguir padrões rígidos de controle SaaS multi-tenant:

*   **Identificadores Obrigatórios (Contexto)**:
    *   `TenantId`: Isolamento de dados entre empresas.
    *   `BranchId`: Identificação da filial emissora.
    *   `UserId`: Operador responsável pela alteração.
    *   `TerminalId`: Dispositivo físico onde a transação foi originada.
    *   `CorrelationId`: UUID único associado a cada requisição HTTP para rastrear a chamada nos logs fiscais do backend.
*   **Atomicidade**: O cancelamento de uma venda com NFC-e deve rodar sob uma transação de banco de dados (`AppDbContext.Database.BeginTransactionAsync`). Se a resposta da SEFAZ falhar ou o estoque falhar ao reverter, o estado financeiro e de estoque do banco sofre Rollback total.
*   **Idempotência**: Toda requisição de cancelamento deve conter um cabeçalho `X-Idempotency-Key` (UUID da tela). O backend valida se a nota já sofreu evento de cancelamento para evitar duplicidade de chamadas SEFAZ.
