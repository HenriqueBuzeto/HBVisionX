# 13 — PLANO DE SANEAMENTO PROGRESSIVO POR MÓDULO E DEPENDÊNCIA

Para conduzir o HB Vision X até a prontidão completa sem desorganizar o código existente, estabelecemos a seguinte sequência estruturada:

---

## FASE 0 — SEGURANÇA E FUNDAÇÃO CRÍTICA (PRÉ-REQUISITOS P0/P1)
- [ ] **0.1:** Aplicar patch de isolamento estrito de sessões no BFF com `Map<sessionKey, Promise>` (eliminando a variável global `activeRefreshPromise`).
- [ ] **0.2:** Aplicar transação com lock pessimista `SELECT ... FOR UPDATE` no `AdminTrustReleaseService.cs`.
- [ ] **0.3:** Elevar o Next.js para a versão segura `14.2.26` (mitigando CVE-2025-29927 e CVE-2025-30218).
- [ ] **0.4:** Equalizar o catálogo comercial para **Basic R$ 299,00** e **Pro R$ 499,00** no backend e frontend.
- [ ] **0.5:** Reexecutar toda a suíte xUnit e Vitest garantindo 100% de testes aprovados em base limpa.

---

## FASE 1 — BASE OPERACIONAL: CADASTROS E PRODUTOS ÓPTICOS
- [ ] **1.1:** Homologar busca paginada com filtro inteligente por Marca, Categoria e Tipo de Lente.
- [ ] **1.2:** Validar bloqueio contra duplicidade de código de barras / EAN por filial.
- [ ] **1.3:** Testar persistência dos dados biométricos e ópticos (DNP, altura de montagem, adicão).

---

## FASE 2 — FRENTE DE CAIXA INTEGRADA (ORÇAMENTOS ➔ VENDAS ➔ PDV ➔ CAIXA)
- [ ] **2.1:** Homologar conversão atômica de Orçamento para Venda (travando o status para evitar venda duplicada).
- [ ] **2.2:** Validar concorrência de múltiplos operadores vendendo a última peça de estoque.
- [ ] **2.3:** Validar fechamento de caixa diário com conferência cega (dinheiro, cartão e Pix).

---

## FASE 3 — OPERAÇÃO ÓPTICA E ESTOQUE (ORDEM DE SERVIÇO ➔ LABORATÓRIO ➔ KARDEX)
- [ ] **3.1:** Validar emissão da ficha técnica da OS para laboratório terceirizado com controle de datas de entrega.
- [ ] **3.2:** Homologar baixa física de armação e lentes no Kardex vinculado ao número da OS.
- [ ] **3.3:** Testar transferências entre filiais com conferência de entrada física no destino.

---

## FASE 4 — FINANCEIRO E CRM (RECEBÍVEIS ➔ BAIXA ➔ LIMITE ➔ PÓS-VENDA)
- [ ] **4.1:** Homologar controle de crediário próprio (carnês da ótica) com juros/multa parametrizados.
- [ ] **4.2:** Integrar baixa de parcelas em dinheiro com alimentação automática do fluxo de caixa e limite do cliente.
- [ ] **4.3:** Validar relatórios de DRE e curva ABC de produtos mais vendidos com base real de banco.

---

## FASE 5 — SIMULAÇÃO PILOTO EM STAGING (DUAS ÓTICAS SINTÉTICAS)
- [ ] **5.1:** Cadastro da **Ótica Piloto A** (1 filial) e **Ótica Piloto B** (matriz + filial).
- [ ] **5.2:** Execução de 5 dias de rotina simulada completa (vendas, caixa, OS, compras e transferências).
- [ ] **5.3:** Simulado de restauração física de banco de dados (`pg_restore` cronometrado).
- [ ] **5.4:** Emissão do parecer final de homologação para entrada de clientes reais.
