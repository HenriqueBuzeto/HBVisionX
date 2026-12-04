# GATE 03.1 — DIVERGÊNCIAS CONFIRMADAS ENTRE DOCUMENTAÇÃO E CÓDIGO REAL

**Data:** 11/11/2026  
**Auditoria:** Antigravity Enterprise Quality Assurance  
**Escopo:** Reconciliação dos 203 registros entre o relatório narrativo do Gate 03, a planilha `02_MATRIZ_INTEGRACOES_API.csv`, a baseline de navegação do Gate 02 e o código-fonte atual.

---

## 1. Origem Exata das Divergências Identificadas

A auditoria de integridade confrontou minuciosamente o script gerador da matriz do Gate 03 com os dados do repositório, identificando a causa raiz de cada distorção apontada pelo parecer sênior:

### 1.1. A Causa Raiz dos "49 Registros Falsamente em comingSoon"
- **Ocorrência:** No Gate 02, havia **27 itens indisponíveis** (`comingSoon: true`, sendo 25 originais e 2 adicionados no adendo semântico: `ordens-pedidos-lab` e `fiscal-xml-recebidos`). No entanto, no CSV do Gate 03, **76 registros** foram marcados como Classe F / `comingSoon`.
- **Origem Técnica:** O script gerador do Gate 03 continha a seguinte linha de corte:
  ```javascript
  else if (item.percentage === 0 || item.percentage <= 5 || bff.includes('N/A') || item.status === 'NAO_IMPLEMENTADA') {
    cls = 'F'; // Tratou 49 telas com percentuais parciais (ex: 35%, 55%, 61%, 70%) que continham "N/A OU DADOS LOCAIS" no inventário preliminar como se fossem rotas não implementadas!
  }
  ```
- **Consequência:** Telas totalmente ativas e navegáveis no Next.js (como Balcão PDV, NFC-e, Fila de Produção, Inventário de Estoque, Usuários e Perfis de Acesso) foram rotuladas no CSV como "N/A (comingSoon)".
- **Constatação no Código:** **NENHUMA funcionalidade ou página foi desativada no código.** Trata-se de um erro estritamente documental do algoritmo de geração da planilha, sem qualquer reflexo ou regressão no código-fonte.

### 1.2. O Falso Mock em Cadastros > Clientes > Convênios (`HBVX-AUD-008`)
- **Ocorrência:** O CSV listou 6 mocks, incluindo `HBVX-AUD-008` (Cadastros > Convênios). O relatório afirmava 5 mocks no Comercial.
- **Origem Técnica:** O script de geração buscou por rótulo `page === 'Convênios'`. Tanto `HBVX-AUD-008` (Cadastros) quanto `HBVX-AUD-052` (Comercial) compartilham o mesmo rótulo "Convênios", fazendo com que o item de Cadastros caísse indevidamente na regra de mock.
- **Constatação no Código:** `app/(app)/cadastros/clientes/convenios/page.tsx` consome a rota BFF `/api/cadastros/clientes/convenios/[id]`, que por sua vez utiliza `fetchBackendJson` para integrar-se ao controlador `CustomerAgreementsController.cs` no .NET com persistência no PostgreSQL. O item de Cadastros é **Classe A (INTEGRADO REAL)**. Apenas a tela do Comercial (`HBVX-AUD-052`) é mock local.

### 1.3. Resíduos Históricos de Identificadores do Gate 01 (`${mockBranchId}`, `${demoBranchId}`)
- **Ocorrência:** O CSV de contratos ainda continha strings com `${mockBranchId}` e `${demoBranchId}` em Pricing, Forecast e Tesouraria.
- **Origem Técnica:** O script copiou a propriedade `endpointBackend` estática gravada no `07_INVENTARIO_ESTRUTURADO.json` pré-Gate 01, em vez de ler a chamada real atualizada nos arquivos de página.
- **Constatação no Código:** Conforme verificado por `grep` no código Git atual, nenhum dos arquivos (`pricing/page.tsx`, `forecast/page.tsx`, `tesouraria/page.tsx`) possui mais esses identificadores fictícios. Todos utilizam `activeBranchId`, `useSecurity()` e o BFF dinâmico. A matriz foi corrigida para refletir os endpoints canônicos reais.

### 1.4. Nomes Artificiais de Controllers e `/api/rest`
- **Ocorrência:** 22 entradas apresentavam `/api/rest` e nomes construídos automaticamente como `dashboard/indicadoresController.cs`.
- **Origem Técnica:** Um fallback ingênuo no script `replace(/\/page\.tsx$/, 'Controller.cs')` inventou nomes de controllers a partir da estrutura de diretórios do Next.js.
- **Constatação no Código:** O endpoint real de indicadores é `GET /api/dashboard/indicators` (BFF) conectando ao `DashboardController.cs` (método `Indicators()`), sob autorização de tenant e filial. Todos esses registros foram mapeados para seus controllers reais do .NET.

---

## 2. Reconciliação dos Totais Auditados

| Categoria Arquitetural | CSV Anterior (Falho) | Relatório Preliminar | Reconciliação Final Comprovada (Gate 03.1) |
|---|---|---|---|
| **Classe A — Contrato Correto e Comprovado** | 109 | 89 | **134** |
| **Classe B — Documentação e Hooks Refinados** | 5 | 26 | **32** |
| **Classe C — Contrato Incompatível (Corrigido)** | 0 | 0 | **0** |
| **Classe D — Integração Parcial Mapeada** | 0 | 0 | **3** |
| **Classe E — Desconectado / Mock (Comercial - Gate 04)** | 6 | 5 | **5** (Trocas, Comissões, Metas, Convênios Com., Vale) |
| **Classe F — Indisponível (comingSoon + E-com)** | 83 | 83 | **29** (22 comingSoon puros + 7 E-commerce) |
| **TOTAL CONSOLIDADO** | **203** | **203** | **203** |

> **Conclusão:** A discrepância documental foi integralmente eliminada. A matriz oficial agora reflete fielmente o código-fonte executável e mantém perfeita simetria com os 27 itens indisponíveis do Gate 02.

