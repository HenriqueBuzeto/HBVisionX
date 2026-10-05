# SPRINT 3.0 - OPTICAL STOCK PLAN

Este documento descreve a divisão estratégica de escopo e as especificações para as fases da Sprint 3.0.

---

## Divisão de Escopo

### Sprint 3.0A — Cadastros Óticos e Receitas (Foco Atual)
O objetivo principal desta fase é estabelecer a base sólida de cadastros específicos do nicho de óptica:
1. **ProductType**: Classificação obrigatória de todos os produtos comercializados (frame, lens, contact_lens, accessory, service, assembled_glasses).
2. **Extensões de Produto (1:1)**:
   - `Frame`: Armações com propriedades físicas de aro, ponte, haste, cor, marca, etc.
   - `Lens`: Lentes de grau com índice de refração e propriedades de tratamentos ópticos.
3. **Parceiros Reais**:
   - `Supplier`: Cadastro de fornecedores com CNPJ/CPF, Inscrição Estadual, contato, telefone, e status.
   - `Laboratory`: Cadastro de laboratórios parceiros com CNPJ/CPF, telefone, e prazo de entrega padrão.
4. **Receitas Oftálmicas**: Parâmetros das receitas do cliente, com validações numéricas estritas no backend.
5. **Ordem de Serviço (OS) Base**: Criação da OS no status `draft` vinculando cliente, receita, e itens de serviço/produtos.
6. **OpticalWorkOrderItems & StatusHistory**: Estrutura detalhada de itens da OS e trilha de auditoria completa de status.

---

### Sprint 3.0B — Entrada XML Simulada e Estoque Avançado (Fase Posterior)
Esta fase cobrirá a automação de recebimentos e a movimentação avançada do estoque:
1. **Entrada de Mercadoria**: Importador baseado em parse de XML simulado de notas fiscais de entrada (upload de arquivos `.xml` simulados).
2. **Matching & SKU**: Motor de correspondência de itens por código de barras/fabricante e geração automática de novos SKUs.
3. **Divergências**: Controle e registro de divergências físicas de quantidade e financeiras de custo.
4. **Ordens de Compra**: Criação e acompanhamento de `PurchaseOrder`, `PurchaseOrderItem` e `SupplierInvoice`.
5. **Movimentações Avançadas**: Registro de tipos de estoque adicionais como `purchase_in`, `purchase_return`, `loss`, `damage`, `assembly_consumption`, e `assembly_production`.
