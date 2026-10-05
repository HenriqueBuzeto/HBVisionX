# Relatório de Implementação e Homologação Técnica — Sprint 3.0B

## Entrada XML Simulada, Compras e Estoque Avançado

Este documento apresenta a especificação técnica e o resultado da validação dos requisitos desenvolvidos durante a Sprint 3.0B. O objetivo principal foi consolidar a entrada de mercadorias no estoque via simulação de notas fiscais (XML) em duas etapas, o controle de compras associado a fornecedores e os logs de divergências de quantidade/custo, bem como reforços de concorrência e integridade do estoque.

---

## 1. Escopo e Requisitos Entregues

### 1.1 Controle de Compras (`PurchaseOrder`)
* **Status `partially_received`**: Implementado suporte a recebimentos parciais de ordens de compra. Quando apenas uma fração da quantidade comprada é registrada no XML, o status do pedido é automaticamente promovido a `partially_received` em vez de `received`.
* **Relações de Entidades**: Criadas as tabelas e modelos de domínio para:
  * `PurchaseOrder` (com isolamento por Tenant e Branch)
  * `PurchaseOrderItem` (com rastreamento de quantidade pedida e recebida)
  * `SupplierInvoice` (vinculada à chave de acesso XML de 44 dígitos)
  * `StockImportDiscrepancy` (entidade para registro estruturado de divergências)

### 1.2 Importação XML em Duas Etapas
* **`/api/stock/import-xml/preview` (Preview)**:
  * Realiza o parse do arquivo XML sem persistir dados nem alterar o estoque.
  * Associa itens do XML com produtos cadastrados (via EAN/Código de Barras ou código de fabricante).
  * Gera sugestões de SKU automático caso o item não esteja cadastrado.
  * Valida e reporta divergências físicas e financeiras de forma clara.
* **`/api/stock/import-xml/confirm` (Confirmação)**:
  * Processa transacionalmente o recebimento.
  * Cria o registro da `SupplierInvoice`.
  * Cria movimentos de estoque do tipo `purchase_in`.
  * Incrementa os saldos físicos (`StockBalance`).
  * Atualiza o status e as quantidades recebidas do `PurchaseOrder`.
  * Persiste divergências de quantidade e custo na tabela `StockImportDiscrepancy`.
* **Regra de Custo**: Divergências financeiras (custo do XML maior ou menor que o custo cadastrado no produto) geram alertas e registros estruturados, mas **não** alteram o custo padrão do produto automaticamente, preservando a integridade financeira histórica.

### 1.3 Integridade e Segurança do Estoque
* **Bloqueio de Duplicidade (409 Conflict)**: Validação estrita que rejeita a importação de uma mesma `AccessKey` (Chave de Acesso) de 44 dígitos para a mesma filial do Tenant.
* **Segurança Concorrente**: O ajuste e atualização de `StockBalance` durante o recebimento do XML é feito com transações seguras utilizando travas de concorrência (`SELECT FOR UPDATE` simulado com concorrência otimista/pesquisa apropriada no banco).
* **Movimentações Manuais**: A API de movimentações manuais (`POST /api/stock/movements`) foi estendida para exigir obrigatoriamente um campo `Reason` preenchido sempre que o tipo de movimento for manual (como `loss`, `damage`, `inventory_adjustment`, etc.).

---

## 2. Cobertura de Testes Automatizados

A suíte de testes xUnit foi expandida com os seguintes cenários estruturados na classe `Sprint30BTests`:

1. **`ImportXml_DuplicateAccessKey_ReturnsConflict`**: Valida que a importação de um XML com chave de acesso já importada na mesma filial resulta em `409 Conflict`.
2. **`ImportXmlPreview_DoesNotChangeStock`**: Garante que o endpoint `/preview` não grava notas fiscais, não gera movimentações e não altera saldos no banco de dados.
3. **`ConfirmImport_CreatesInvoiceMovementsBalances`**: Valida a gravação transacional da nota fiscal (`SupplierInvoice`), a criação dos movimentos `purchase_in` e a atualização correta do saldo físico.
4. **`ManualStockMovement_RequiresReason_ForLossDamageAdjustment`**: Garante que movimentações manuais sem justificativa (`Reason`) retornem `400 Bad Request`.
5. **`PurchaseOrder_BecomesPartiallyReceived_WhenOnlySomeItemsArrive`**: Valida a transição de status para `partially_received` em compras parciais.
6. **`CostDifference_CreatesDiscrepancy_WithoutAutoUpdatingCost`**: Confirma que divergências de custo de produtos geram registros estruturados na entidade `StockImportDiscrepancy` e não modificam o valor no cadastro do produto.

### Resultado dos Testes:
* **Total de Testes executados**: 81
* **Testes bem-sucedidos**: 81
* **Falhas**: 0
* **Status**: Aprovado com sucesso ✅

---

## 3. Código de Parse Invariante de Região (Cultura)

Para evitar incompatibilidades de formatação decimal em ambientes com localizações e configurações regionais distinctas (como o separador decimal `,` do Brasil), todos os números de ponto flutuante e decimais nos arquivos XML e nos registros de divergências estruturados são lidos e formatados explicitamente com a cultura invariante (`CultureInfo.InvariantCulture`), mitigando falhas de build/testes em sistemas configurados em `pt-BR`.
