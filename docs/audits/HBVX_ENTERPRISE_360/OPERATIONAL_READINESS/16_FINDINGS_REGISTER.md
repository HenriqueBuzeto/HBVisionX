# 16 — REGISTRO INDIVIDUAL DE ACHADOS DA AUDITORIA OPERACIONAL (FINDINGS REGISTER)

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026

---

## 1. TABELA CONSOLIDADA DE ACHADOS TÉCNICOS E OPERACIONAIS

| ID do Achado | Módulo Afetado | Descrição do Problema | Severidade | Causa Raiz Comprovada | Impacto Operacional na Ótica | Status |
|---|---|---|:---:|---|---|:---:|
| **HBVX-OPS-001** | PDV / Vendas | Risco de perda de idempotência por geração aleatória no backend | **ALTA** | O backend C# usa `Guid.NewGuid().ToString()` se o header `Idempotency-Key` não for enviado pelo cliente | Em caso de retry por lentidão de rede, uma segunda venda pode ser criada | **RESOLVIDO** (Saneado via Header BFF + 400 Bad Request no backend; doc 05) |
| **HBVX-OPS-002** | Orçamentos | Possibilidade de conversão simultânea do mesmo orçamento | **ALTA** | Falta bloqueio pessimista ou transacional atômico no momento em que o orçamento muda para `ConvertedToSale` | Dois vendedores atendendo o mesmo cliente podem gerar duas vendas para um único orçamento | **RESOLVIDO** (Lock pessimista `SELECT FOR UPDATE` + OCC + idempotência atômica no PostgreSQL; doc 06) |
| **HBVX-OPS-003** | Ordens de Serviço | Descolamento entre OS de laboratório e baixa de armação/lente | **MÉDIA** | A baixa de estoque é disparada na Venda, mas a OS de laboratório permite substituição de lente sem estorno | Risco de discrepância entre o Kardex físico e o que foi enviado ao laboratório | **RESOLVIDO** (Integração canônica OS/Laboratório/Remake com Kardex `REMAKE_OUT`, preservação de snapshots, validação de propriedade do material e testes PostgreSQL 8/8; doc 08) |
| **HBVX-OPS-004** | Financeiro / CRM | Baixa de recebível não reflete em tempo real no limite de crédito | **MÉDIA** | Tabela `customer_credit_limits` mantém saldo desatualizado até que haja recálculo sob demanda | O cliente paga a dívida no caixa, mas o sistema pode continuar bloqueando novas compras a prazo | **RESOLVIDO** (Sincronização atômica pós-baixa/estorno + anti-overbooking `SELECT FOR UPDATE` entre filiais + faturamento crediário no PDV; doc 07) |
| **HBVX-OPS-005** | Segurança / Next.js | Versão 14.2.0 instalada com vulnerabilidades de DoS conhecidas | **ALTA** | Next.js 14 está fora de suporte oficial e versões anteriores a 14.2.26 possuem CVEs | Risco de negação de serviço ou bypass em cabeçalhos internos de middleware | **RESOLVIDO** (Migrado para Next.js 15.5.28 LTS) |
| **HBVX-OPS-006** | Testes / Pricing | Teste E2E de planos comerciais falhando por diferença de R$ 0,90 | **BAIXA** | O teste espera R$ 299,00 e o catálogo define R$ 299,90 | Quebra a esteira de CI/CD automatizada impedindo homologação limpa | **RESOLVIDO** (Gate 4 implementado) |
| **HBVX-OPS-007** | Modo Confiança | Falha de sintaxe em índice de concorrência com função `now()` | **ALTA** | Tentativa de criar índice parcial no PostgreSQL usando expressão volátil não determinística | Falha na execução da migration ou inconsistência na trava de inadimplência | **RESOLVIDO** (Gate 3 implementado) |
| **HBVX-OPS-008** | Autenticação / Sessão | Cookies sem flags consistentes de segurança e sem renovação suave | **MÉDIA** | Middleware do Next.js e BFF não compartilham a mesma rotina de expiração | Operador de caixa pode ser desconectado no meio do registro de itens | **RESOLVIDO** (Gate 1 implementado) |
| **HBVX-OPS-009** | Vendas ➔ OS | Venda óptica não cria Ordem de Serviço real no PostgreSQL | **CRÍTICA (P0)** | `TriggerOSWorkflowAsync` em `SaleCompletionService` apenas atualiza flags na `Sale` e não persiste `OpticalServiceOrder` | Venda é concluída no PDV mas a OS não chega ao laboratório, quebrando o fluxo da ótica | **RESOLVIDO** (Persistência atômica transacional no PostgreSQL; doc 05) |
| **HBVX-OPS-010** | Homologação / Gate 09 | Risco de sobrescrita e poluição do banco `otica_dev` por automação E2E | **CRÍTICA (P0)** | Seed e reset de jornadas de teste apontando inadvertidamente para banco de desenvolvimento | Corrupção ou perda de dados de demonstração/desenvolvimento ativos | **RESOLVIDO** (Gate 09-B/C: Banco isolado `hbvx_gate09_e2e` + `DatabaseEnvironmentPreflight` fail-closed com 5 testes de contraprova; doc 09D) |
| **HBVX-OPS-011** | Autenticação E2E | Ausência de chaves de assinatura JWT em ambiente de teste automatizado | **ALTA** | Ambiente `Gate09E2E` sem chaves de configuração no appsettings específico | Erro 500 no login durante execuções automatizadas Playwright | **RESOLVIDO** (Gate 09-C: Configuração de JWT e webServer no Playwright saneados com 13/13 PASS) |

