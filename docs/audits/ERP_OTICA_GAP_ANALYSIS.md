# ERP ÓticaSaaS - Gap Analysis & Risco Operacional

Este documento mapeia as lacunas técnicas e operacionais identificadas no código-fonte atual do **ÓticaSaaS**, fornecendo as evidências de arquivos e bancos para planejamento seguro das sprints.

---

## 1. Matriz de Gaps Detalhada (Auditoria Técnica)

| Área | Funcionalidade | Status | Tipo | Arquivo/Controller/Tabela/Tela de Evidência | Risco | Prioridade | Correção Sugerida |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: | :--- |
| **Financeiro** | Baixa Proporcional FIFO | Ausente | Confirmado | **Backend**: `FinancialController.cs:167` (`PayReceivable` faz apenas baixa total da parcela informada). <br>**Tabelas**: Falta tabela `ReceivablePaymentAllocation`. <br>**Frontend**: `app/(app)/financeiro/receber/page.tsx` (não possui checkbox de seleção múltipla ou botão de recebimento proporcional). | Erro no cálculo de saldos em atraso; cobranças indevidas de clientes. | **P0** | Criar endpoint `POST /api/financial/receivables/pay-batch` no backend com lock exclusivo de linhas e salvar alocações na tabela relacional. |
| **Financeiro** | Bloqueio Preventivo sem Caixa | Ausente | Confirmado | **Backend**: `FinancialController.cs` e `SalesController.cs` não possuem validação da sessão ativa do usuário logado na execução de postagem financeira. | Vendas criadas flutuando sem fechamento contábil diário associado. | **P0** | Criar um Action Filter ou Middleware (`ValidateCashSessionAttribute`) que injeta a validação em rotas críticas. |
| **Financeiro** | Estorno Financeiro Não-Destrutivo | Ausente | Confirmado | **Backend**: `FinancialController.cs` não possui rota de estorno de recebimento. As parcelas sofrem exclusão lógica (`DeletedAt`) via `DeleteReceivable`. | Perda de integridade histórica e de auditoria de alterações do caixa. | **P0** | Implementar `POST /financial/receivables/reversal/{id}` gerando movimento negativo de caixa e restaurando o status da parcela. |
| **Segurança** | Controle de Idempotência Persistente | Ausente | Confirmado | **Backend**: Sem tabela `IdempotencyRecord` mapeada no Entity Framework. Falha se contêineres reiniciarem durante processamentos críticos. | Recebimentos duplicados de parcelas e duplicidade no registro de vendas físicas. | **P0** | Criar a tabela `IdempotencyRecord` com suporte a expiração de chaves no banco PostgreSQL. |
| **Fiscal** | Controle de Prazo para Cancelamento | Incompleto| Confirmado | **Backend**: `FiscalDocumentsController.cs` permite requisição de cancelamento a qualquer momento, sem validação da data de emissão contra os 30 minutos regulamentares da SEFAZ. | Rejeição imediata da nota pela SEFAZ ou processo fiscal contra a ótica por cancelamento intempestivo. | **P0** | Inserir verificação no backend comparando `DateTimeOffset.UtcNow` com a propriedade `SoldAt` da venda associada. |
| **Cadastro Ótico**| Parâmetros e Ordem de Serviço (OS) | Ausente | Confirmado | **Backend**: Inexistência de entidades `OpticalOrderService` e `OpticalMeasurements` em `OticaSaas.Domain/Entities`. <br>**Tabela**: Falta migração no banco de dados. <br>**Frontend**: Rota `ordens-servico` está vazia. | O sistema funciona como um varejo genérico, impossibilitando a gestão de laboratório e montagem ótica. | **P1** | Criar as entidades de OS no domínio, rodar migrations no Postgres e implementar o kanban de montagem no frontend. |
| **Estoque** | Entrada via XML (De-Para EAN/SKU) | Ausente | Confirmado | **Backend**: `StockController.cs` não possui lógica de parser de XML da NFe ou de-para de produtos. | Entrada manual lenta, sujeita a erro de digitação de custos e duplicidade de itens. | **P1** | Implementar `POST /stock/import-xml` usando leitor LINQ-to-XML, validando chave de acesso única para evitar importação dupla. |
| **CRM** | Monitoramento de Receita Antiga | Ausente | Confirmado | **Backend**: `NextBestActionService.cs` analisa apenas compras gerais, não avalia a expiração (12 meses) de prescrições óticas. | Perda de vendas de renovação de grau e relacionamento ineficaz. | **P2** | Adicionar coluna `PrescriptionDate` no modelo de dados e adicionar trigger de CRM para contatos de 11 meses. |
| **Segurança** | Automação e Restore de Backup | Ausente | Confirmado | **Backend**: Entidade `BackupHistory` existe, mas não há script/job rodando o pg_dump de forma automatizada no tenant. | Perda total de dados de clientes em falha crítica de infraestrutura. | **P2** | Desenvolver script Powershell/Worker C# integrado ao crontab do Postgres para rodar dump criptografado diário. |

---

## 2. Objetividade na Classificação de Prioridades

*   **P0 (Crítico - Bloqueador de Lançamento)**: Inconsistências fiscais imediatas (SEFAZ), furos financeiros ou falhas de concorrência que quebram o fechamento do caixa da loja física.
*   **P1 (Alto - Core da Ótica)**: Operação do produto principal (montagem de óculos, controle de receitas e laboratório).
*   **P2 (Médio - Backoffice e Segurança)**: Automações secundárias, relatórios consolidados do financeiro e políticas automatizadas de backup.
*   **P3 (Baixo - Melhorias de Experiência)**: Micro-animações e dashboards secundários.
