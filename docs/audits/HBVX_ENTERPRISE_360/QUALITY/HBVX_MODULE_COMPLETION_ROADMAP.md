# HB VISION X — ROADMAP REAL DE FINALIZAÇÃO DOS MÓDULOS
## Planejamento Sequencial e Priorizado para Prontidão Enterprise

**Data da Retificação:** 09/11/2026  
**Status Comercial:** `NO-GO PARA CLIENTES REAIS`  
**Objetivo:** Guiar a equipe de engenharia na conclusão exata das pendências identificadas na Auditoria Enterprise 360°, sem retrabalho, sem duplicar estruturas de banco e sem criar funcionalidades supérfluas.

---

## 1. Fases de Execução do Roadmap

```mermaid
flowchart TD
    F1["Fase 1: Balcão, Caixa e Operação de Loja (Imprescindível para Piloto)"] --> F2["Fase 2: Conectores Externos & Mensageria Fiscal (SEFAZ e Asaas)"]
    F2 --> F3["Fase 3: Automações Avançadas, CRM & Expansão (Pós-Piloto)"]
```

---

## 2. Detalhamento das Tarefas Técnicas Priorizadas

### FASE 1: Balcão da Ótica, Fechamento de Caixa & OS (Prioridade P1 — Imediata)

| ID | Módulo | Problema / Pendência Real | Arquivos Envolvidos | Backend | Frontend | Banco de Dados | Critério de Aceite | Status |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **TSK-01** | **PDV & Caixa** | Fechamento cego expunha saldo esperado ao operador no formulário `CloseCashForm`. | `app/(app)/financeiro/caixa/page.tsx`<br>`FinanceCashSessionsController.cs` | Mantido endpoint com apuração server-side do saldo e divergência, registro de auditoria e resposta sanitizada por alçada. | Removido pré-preenchimento, input em branco com autofocus, cartões de esperado e divergência restritos a gerentes (`cash.balance.view`). | **NENHUMA NOVA MIGRATION.** Colunas `OpeningAmount` e `ClosingAmount` já existentes na tabela `cash_sessions`. | Operador insere valor físico contado sem visualizar saldo contábil; divergência apurada exclusivamente no backend com trilha de auditoria e suíte automatizada. | **CONCLUÍDO (VERIFICADO)** |
| **TSK-02** | **OS Óptica** | Ausência de layout de impressão limpo para envelope de laboratório e via de bancada. | `app/(app)/comercial/ordens-servico/[id]/imprimir/page.tsx`<br>`components/optical/print/OSEnvelopePrint.tsx`<br>`components/optical/print/OSWorkbenchPrint.tsx`<br>`OpticalServiceOrderConfiguration.cs` | Endpoint BFF e backend fornecendo DTO completo com dados ópticos, medidas em mm, armação e tolerâncias de conversão resiliente. | Componentes dedicados com media print A4/térmica, código de barras Code 128 (SVG nativo), sem vazamento de margem comercial. | Nenhuma mudança estrutural destrutiva. Mapeamento owned `service_order_lab_trackings` e conversões seguras. | Impressão imediata da OS contendo dados de OD/OE, DNP, Altura e armação com contraprova no navegador. | **CONCLUÍDO (VERIFICADO)** |
| **TSK-03** | **Estoque** | Inventário físico não suporta leitura contínua com leitor de código de barras. | `app/(app)/estoque/inventario/[id]/executar/page.tsx`<br>`components/inventory/scanner/InventoryContinuousScanner.tsx`<br>`StockInventoryController.cs`<br>`ScanInventoryBarcodeCommandHandler.cs` | Endpoint de scan contínuo com deduplicação, feedback sonoro e retificação auditada com preservação do Kardex. | Interface com autofocus persistente, bip auditivo via Web Audio API, contagem incremental e modal de retificação. | **NENHUMA NOVA MIGRATION.** A tabela `stock_inventory_counts` já existe. | Usuário bipa 50 peças em sequência sem perder o foco do leitor; divergências apuradas na máquina de estados com teste E2E aprovado. | **CONCLUÍDO (VERIFICADO)** |

---

### FASE 2: Conectores Externos & Mensageria Fiscal (Prioridade P1 — Bloqueante Comercial)

| ID | Módulo | Problema / Pendência Real | Arquivos Envolvidos | Backend | Frontend | Banco de Dados | Critério de Aceite | Status |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **TSK-04** | **Fiscal** | Emissão de NFC-e para venda balcão não homologada na SEFAZ. | `FiscalNfceController.cs`<br>`FiscalDocumentDownloadsController.cs`<br>`FiscalDocumentCancelController.cs`<br>`NfceDanfePrint.tsx`<br>`FiscalStatusModal.tsx` | Emissão síncrona mock, validação pré-vôo completa (NCM, CFOP, CRT, CSC, CNPJ/IE, endereço), cancelamento legal em até 30 min e download de XML/PDF. | Componente regulamentar de DANFE NFC-e térmico 80mm com chave em 11 blocos de 4 dígitos, Code 128 e QR Code, além de botões de download e visualização. | **NENHUMA NOVA MIGRATION.** Tabelas `fiscal_documents`, `fiscal_files`, `fiscal_company_settings` e `fiscal_series` integradas. | Venda no PDV dispara emissão síncrona, salva XML/PDF, renderiza DANFE com fidelidade fiscal e permite cancelamento legal auditado. Classificado como `FISCAL_INTERNAL_CORE_VERIFIED` com pendência externa `SEFAZ_HOMOLOGATION_PENDING`. | **CONCLUÍDO (VERIFICADO INTERNO)** |
| **TSK-05** | **Billing Asaas** | Homologação com credenciais reais da API Sandbox do Asaas pendente. | `WebhooksAsaasController.cs`<br>`BillingController.cs` | Injetar `Asaas:ApiKey` autorizada e validar chamadas HTTP externas com o gateway. | Tela de cobrança exibe QR Code real gerado pelo provedor Sandbox. | Nenhuma alteração estrutural. | Webhook real recebido do Asaas processado com sucesso na base de homologação com concorrência `FOR UPDATE`. | **PENDENTE DE API KEY** |

---

### FASE 3: CRM, Automações & Pós-Venda (Prioridade P2 — Pós-Piloto)

| ID | Módulo | Descrição do Escopo | Classificação | Justificativa de Prioridade |
| :---: | :--- | :--- | :---: | :--- |
| **TSK-06** | **CRM & WhatsApp** | Automação de aviso de aniversário e receita via WhatsApp Business API oficial ou gateway parceiro. | `P2` | A operação de balcão e vendas de uma ótica não depende de disparo de mensagens de marketing. |
| **TSK-07** | **Compras & XML** | Importação direta e mapeamento de produtos desconhecidos a partir do XML da NFe de fornecedor. | `P2` | Entrada de mercadorias pode ser realizada via pedidos de compra ou conferência manual no piloto. |
| **TSK-08** | **Conciliação CNAB** | Leitura automática de extratos bancários de liquidação (CNAB 240/400 e OFX). | `P2` | Baixas e amortizações de carnês e títulos são realizadas pelo módulo financeiro em tela. |
