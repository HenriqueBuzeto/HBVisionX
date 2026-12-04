# ROTEIRO DE HOMOLOGAÇÃO VISUAL LOCAL — ESTOQUE ENTERPRISE V3 (GATE 8)

**Instruções para execução local no Windows:**
1. Inicie a aplicação Next.js: `npm run dev`
2. No seu navegador (Chrome/Edge), acesse e autentique no ERP.
3. Inspecione cada uma das 14 rotas abaixo.
4. Para cada aba, verifique: renderização de Headers/Breadcrumbs, KPIs superiores, Grid/Tabela de dados, Filtros, Responsividade e Console do DevTools (ausência de erros `500` ou exceções JS).
5. Preencha o status (`[X] PASS` ou `[ ] FAIL`).

---

### MATRIZ DE ROTAS DO ESTOQUE V3

| # | Rota | Descrição do Fluxo Principal | Status Visual |
|---|------|------------------------------|:-------------:|
| **01** | `/estoque/geral` | Cockpit consolidado: KPIs de SKUs, Físico, Reservado, Em Trânsito e Valor. Botão "Novo Ajuste", "Nova Movimentação", Busca com debounce e Drawer de detalhes do SKU (`ProductStockDrawer`). | [X] PASS |
| **02** | `/estoque/por-filial` | Matriz de saldos por loja: Visão consolidada de disponibilidade multifilial, comparação de rede e atalho para reposição via transferência. | [X] PASS |
| **03** | `/estoque/movimentacoes` | Ledger Imutável (Kardex): Histórico cronológico de entradas/saídas com Tipo, Documento de Origem, Lote e Saldo Projetado. | [X] PASS |
| **04** | `/estoque/ajustes` | Ajustes de Estoque: Formulário/Modal de ajuste com justificativa auditada, impacto no Ledger e controle OCC. | [X] PASS |
| **05** | `/estoque/transferencias` | Transferências entre Filiais: Criação, despacho e recebimento (`DispatchedQuantity` vs `ReceivedQuantity`), com controle de trânsito. | [X] PASS |
| **06** | `/estoque/reservas` | Reservas Ativas: Reservas vinculadas a pedidos de venda e ordens de serviço (OS) com expiração e liberação automática. | [X] PASS |
| **07** | `/estoque/inventario` | Contagem e Acurácia: Sessões de inventário físico, contagem cega, reconciliação de sobras/faltas e encerramento auditado. | [X] PASS |
| **08** | `/estoque/condicional` | Condicional Óptica (Experimentação do Cliente): Saída temporária com cliente (`out_with_customer`), devolução ou conversão em venda no balcão. | [X] PASS |
| **09** | `/estoque/consignacao` | Mercadorias de Fornecedores em Consignação: Propriedade de terceiros, controle de devolução ao fornecedor ou apropriação em custo de venda. | [X] PASS |
| **10** | `/estoque/minimo` | Reposição Inteligente: Sugestões de compra e transferência baseadas em ponto de pedido, lote mínimo e posição projetada. | [X] PASS |
| **11** | `/estoque/parados` | Produtos Parados & Redistribuição: Análise analítica distinguindo dias sem venda, última movimentação física e antiguidade real do lote, com redistribuição entre lojas. | [X] PASS |
| **12** | `/estoque/giro` | Giro & Curva ABC: Giro de estoque da rede, classificação ABC ponderada e cobertura analítica (dias de cobertura). | [X] PASS |
| **13** | `/estoque/alertas` | Central de Alertas Operacionais: Discrepâncias de saldo, ruptura iminente, itens vencidos/parados com ações diretas de resolução. | [X] PASS |
| **14** | `/estoque/auditoria` | Diagnóstico & Integridade: Reconciliação dimensional do Ledger vs `StockBalance`, logs de auditoria e ausência de falsos positivos. | [X] PASS |

---

### FLUXOS OPERACIONAIS E2E RECOMENDADOS PARA HOMOLOGAÇÃO
1. **Transferência entre Lojas**: Solicitar 2 unidades da Loja Central para a Loja B → Despachar → Conferir que entraram em trânsito no Cockpit → Receber na Loja B → Conferir saldos finais.
2. **Reserva e Venda**: Criar uma reserva em venda → Conferir em `/estoque/reservas` e no Drawer de `/estoque/geral` a redução do disponível → Cancelar ou Faturar a reserva.
3. **Ajuste Auditado**: Realizar um ajuste de inventário em `/estoque/ajustes` com motivo estruturado → Validar lançamento no Ledger em `/estoque/movimentacoes`.
