# 09 — COBERTURA DE TESTES, SUÍTES EXECUTADAS E LACUNAS DE REGRESSÃO

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Status da Execução:** EVIDÊNCIA FÍSICA DEMONSTRADA

---

## 1. SUÍTE DE TESTES BACKEND (.NET 10 / XUNIT)

- **Projeto de Testes:** `backend/tests/OticaSaas.Api.Tests/OticaSaas.Api.Tests.csproj`
- **Total de Testes Automatizados:** 815 testes.
- **Resultado Executado:**
  - Aprovados: **814 testes (99,88%)**
  - Falhas: **1 teste (0,12%)**
  - Duração: 14 minutos e 19 segundos.
- **Análise da Falha Identificada:**
  - Arquivo: `CleanDatabaseHomologationE2ETests.cs:171`.
  - Asserção: `Assert.Equal(299.00m, basicPrice)` falha porque o plano comercial `Basic` está registrado no catálogo de homologação com o valor de `299.90m`. Trata-se de um desalinhamento de 90 centavos na constante do teste em relação à tabela comercial.

### 1.1. Cobertura dos Módulos Principais
- **Estoque V3 & Kardex:** 142 testes cobrindo entradas, transferências multi-filial com divergência, cálculo de custo médio ponderado e serialização pessimista com `FOR UPDATE`.
- **PDV & Caixa:** 98 testes cobrindo abertura de turno, sangrias, suprimentos, fechamento cego e finalização atômica de vendas.
- **SaaS Billing & Asaas:** 115 testes cobrindo assinatura, ciclo de cobrança, webhooks de confirmação de pagamento e Modo Confiança.
- **Segurança & RBAC:** 180 testes cobrindo autorização por claim de permissão, isolamento multi-tenant por Global Query Filters e expiração de sessão.

---

## 2. SUÍTE DE TESTES FRONTEND (VITEST / JSDOM)

- **Configuração:** `vitest.config.ts` executando em ambiente JSDOM.
- **Total de Testes:** 82 testes em 17 arquivos de especificação.
- **Resultado Executado:** **82 testes aprovados (100%)**.
- **Duração:** 53.67 segundos.
- **Áreas Cobertas:**
  - `test/stock_general.test.tsx`: Renderização da grade consolidada de estoque e filtros.
  - `test/stock_transfers.test.tsx`: Fluxo de despacho e recebimento entre filiais com modal de divergência.
  - `test/stock_kardex.test.tsx`: Histórico imutável de movimentações de produtos.
  - `test/stock_alerts.test.tsx`: Disparo visual de alertas de ponto de pedido e ruptura.
  - `test/pricing_plans.test.tsx`: Validação dos cards de assinatura e checkout.

---

## 3. LACUNAS DE TESTES IDENTIFICADAS (GAPS DE REGRESSÃO)

Apesar da alta taxa de aprovação nas suítes isoladas, foram identificadas as seguintes lacunas de testes integrados ponta a ponta:

1. **Gap 01: Concorrência Extrema em Venda Simultânea da Última Armação**
   - Os testes de estoque validam o bloqueio `FOR UPDATE` em transação C#, mas não há teste de integração simulate-browser disparando duas requisições HTTP paralelas via BFF para a mesma peça de estoque unitário.
2. **Gap 02: Queda de Conexão no Retorno da Finalização do PDV**
   - Não há teste automatizado simulando timeout no browser com a venda já persistida no banco, comprovando que a reconexão recupera o status sem recriar recebíveis ou baixar o estoque novamente.
3. **Gap 03: Conversão Simultânea do Mesmo Orçamento**
   - Falta teste que execute dois operadores clicando simultaneamente em "Converter em Venda" para o mesmo orçamento com status "Aprovado".
4. **Gap 04: Liquidação de Título com Atualização de Limite do Cliente**
   - Falta teste que valide se a baixa de uma parcela de carnê no módulo financeiro desbloqueia imediatamente o limite de compras a prazo na tela do PDV para aquele cliente.
5. **Gap 05: Testes E2E com Browser Real (Playwright/Cypress)**
   - O repositório possui suíte Vitest em JSDOM, mas carece de testes automatizados executando jornadas ponta a ponta em Chromium headless simulando a jornada real de um vendedor no balcão da ótica.
