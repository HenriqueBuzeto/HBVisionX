# 12 — DEPENDÊNCIAS DE SEGURANÇA, INFRAESTRUTURA E OS 9 GATES

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Status:** ALINHAMENTO COM AS DECISÕES DA DIRETORIA E PARECER TÉCNICO

---

## 1. VISÃO GERAL DAS INTERDEPENDÊNCIAS

A auditoria operacional do ERP (atendimento, vendas, estoque, laboratório e financeiro) não pode ser dissociada das fundações de infraestrutura e segurança da informação. As falhas e vulnerabilidades catalogadas nos 9 Gates impactam diretamente a confiabilidade do balcão da ótica:

```
[ Gate 0: Sessão BFF / Cookies ] ──> Garante que o operador de caixa não perca a venda no meio do atendimento
[ Gate 1: Next.js Security ]     ──> Protege o frontend do ERP contra Negação de Serviço e bypass de rotas
[ Gate 2: Modo Confiança Lock ]   ──> Impede que filiais inadimplentes operem indevidamente via race conditions
[ Gate 3: Equalização Preços ]   ──> Alinha contratos comerciais e tabelas de planos SaaS
[ Gate 4: Sandbox Asaas ]        ──> Garante que a cobrança recorrente de mensalidades das óticas seja real
```

---

## 2. STATUS ATUAL DOS GATES E PLANO DE EXECUÇÃO

| Gate | Tema Central | Situação Atual | Decisão Técnica Aprovada |
|---|---|---|---|
| **Gate 0** | Sessões de Autenticação BFF e Cookies | Cookies de sessão JWT sem flags `SameSite=Lax` e `HttpOnly` consistentes | Aplicar patch do `sessionCookies.ts` com isolamento estrito e renovação suave em background |
| **Gate 1** | Vulnerabilidade de Segurança Next.js | Versão instalada: `14.2.0`. 14.2.24 e 14.2.25 possuem CVEs conhecidas | **Etapa Imediata:** Atualizar para `14.2.26` em Staging.<br>**Roadmap Crítico:** Migração definitiva para Next.js 15/16 LTS antes do lançamento comercial. |
| **Gate 2** | Modo Confiança & Concorrência | Tentativa anterior utilizou índice parcial inválido no PostgreSQL | Implementar bloqueio transacional pessimista `SELECT * FROM tenants WHERE id = @id FOR UPDATE` |
| **Gate 3** | Equalização de Preços SaaS | Descompasso entre `pricingPlans.ts` (legado) e `CommercialPlanCatalog.cs` | Atualizar frontend e asserção do teste E2E para os valores canônicos: Basic R$ 299,00 e Pro R$ 499,00 |
| **Gate 4** | Sandbox Asaas E2E | Webhooks simulados com sucesso em ambiente de testes | Validar emissão de boletos reais e sincronização com `tenant_financial_ledgers` |
| **Gates 5-8** | Auditoria e Monitoramento | Logs de auditoria estruturados e métricas de telemetria mapeadas | Integração com Sentry e OpenTelemetry para observabilidade no piloto |

---

## 3. IMPACTO DIRETO NA HOMOLOGAÇÃO COM DADOS REAIS

Nenhum piloto com ótica real com clientes, prescrições médicas e movimentações bancárias poderá ser iniciado antes que os Gates 0, 1 e 2 estejam aplicados e validados em ambiente de Staging com banco de testes limpo.
