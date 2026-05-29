# Agent Routines — Otica Agent Command Center

Este documento explica quando e como usar cada agente do Command Center.

## Agentes de Monitoramento

### watch-logs.js
**Quando usar:** Durante o desenvolvimento para monitorar logs em tempo real

**Comando:**
```bash
npm run watch
```

**O que faz:**
- Monitora `frontend.log` e `backend.log` em tempo real
- Detecta erros automaticamente
- Classifica eventos por tipo e severidade
- Atualiza analytics
- Chama incident-correlator quando detecta erro

**Saída:**
- Eventos em `.dev-agents/logs/events.jsonl`
- Incident history em `.dev-agents/analytics/incident-history.json`

---

## Agentes de Análise

### generate-prompt.js
**Quando usar:** Ao encontrar um erro e querer gerar um prompt para análise

**Comando:**
```bash
npm run prompt "seu erro aqui"
```

**O que faz:**
- Classifica o erro
- Calcula risco
- Recomenda workflow
- Gera prompt contextual
- Salva analytics

**Saída:**
- Prompt em `.dev-agents/prompts/latest.md`
- Analytics atualizados

---

### run-health-check.js
**Quando usar:** Para verificar saúde geral do sistema

**Comando:**
```bash
npm run health
```

**O que faz:**
- Verifica status de build
- Verifica saúde de serviços
- Calcula score de saúde
- Detecta problemas

**Saída:**
- Snapshot em `.dev-agents/snapshots/last-health-check.json`
- Relatório em `.dev-agents/reports/latest-report.md`

---

## Agentes de Inteligência (FASE 3)

### incident-correlator.js
**Quando usar:** Para correlacionar incidentes e detectar padrões

**Comando:**
```bash
npm run intel:correlate
```

**O que faz:**
- Analisa histórico de incidentes
- Detecta erros recorrentes
- Identifica módulos instáveis
- Agrupa incidentes similares

**Saída:**
- Incident history em `.dev-agents/analytics/incident-history.json`
- Recurring errors em `.dev-agents/analytics/recurring-errors.json`

---

### regression-detector.js
**Quando usar:** Para detectar regressões de erros e build

**Comando:**
```bash
npm run intel:regression
```

**O que faz:**
- Compara snapshots de build
- Detecta regressões de erros
- Detecta regressões de build time
- Gera alertas

**Saída:**
- Regression history em `.dev-agents/analytics/regression-history.json`

---

### risk-score-engine.js
**Quando usar:** Para calcular risco atual do sistema

**Comando:**
```bash
npm run intel:risk
```

**O que faz:**
- Calcula score de risco baseado em eventos
- Considera severidade e módulo
- Identifica risco crítico
- Gera alertas

**Saída:**
- Risk history em `.dev-agents/analytics/risk-scores.json`

---

### workflow-recommender.js
**Quando usar:** Para obter recomendação de workflow

**Comando:**
```bash
npm run intel:workflow
```

**O que faz:**
- Analisa eventos recentes
- Recomenda workflow baseado em contexto
- Considera risco e triggers
- Fornece confiança da recomendação

**Saída:**
- Workflow history em `.dev-agents/analytics/workflow-history.json`

---

## Agentes de Git Intelligence (FASE 4)

### git-diff-analyzer.js
**Quando usar:** Para analisar git diff e identificar riscos

**Comando:**
```bash
npm run git:diff
```

**O que faz:**
- Analisa git diff atual
- Identifica arquivos alterados
- Calcula risco por arquivo
- Detecta alterações críticas

**Saída:**
- Snapshot em `.dev-agents/snapshots/last-git-diff.json`
- Relatório em `.dev-agents/reports/git-diff-analysis.md`

---

### commit-risk-summary.js
**Quando usar:** Para gerar resumo de risco de commit

**Comando:**
```bash
npm run git:summary
```

**O que faz:**
- Gera resumo completo de risco
- Combina git diff, risk, e correlações
- Identifica blockers e warnings
- Recomenda ações

**Saída:**
- Relatório em `.dev-agents/reports/commit-risk-summary.md`

---

## Agentes de Runtime Intelligence (FASE 4)

### runtime-monitor.js
**Quando usar:** Para monitorar métricas de runtime

**Comando:**
```bash
npm run runtime
```

**O que faz:**
- Coleta métricas de sistema
- Monitora memória e CPU
- Rastreia uso de processo
- Salva histórico

**Saída:**
- Runtime history em `.dev-agents/analytics/runtime-history.json`

---

### process-health.js
**Quando usar:** Para verificar saúde dos processos

**Comando:**
```bash
npm run process
```

**O que faz:**
- Verifica se processos estão rodando
- Verifica portas em uso
- Calcula status de saúde
- Detecta serviços offline

**Saída:**
- Status de cada processo (Running/Stopped)

---

## Agentes de Proteção (FASE 4)

### tenant-leakage-check.js
**Quando usar:** Para detectar vazamento de tenant

**Comando:**
```bash
node .dev-agents/protection/tenant-leakage-check.js --check
```

**O que faz:**
- Escaneia código por queries sem tenant filter
- Detecta DbContext sem tenant context
- Identifica SQL sem tenant_id

**Saída:**
- Relatório em `.dev-agents/reports/protection/tenant-leakage-check.md`

---

### rbac-check.js
**Quando usar:** Para verificar permissões RBAC

**Comando:**
```bash
node .dev-agents/protection/rbac-check.js --check
```

**O que faz:**
- Verifica controllers sem Authorize
- Detecta rotas admin sem permissão
- Identifica endpoints sem proteção

**Saída:**
- Relatório em `.dev-agents/reports/protection/rbac-check.md`

---

## Agentes de Pre-Deploy (FASE 4)

### pre-deploy-check.js
**Quando usar:** Para validar prontidão de deployment

**Comando:**
```bash
npm run predeploy
```

**O que faz:**
- Orquestra todas as checagens
- Combina git, protection, runtime
- Determina prontidão
- Recomenda workflows

**Saída:**
- Snapshot em `.dev-agents/snapshots/last-pre-deploy-check.json`
- Relatório em `.dev-agents/reports/pre-deploy-readiness.md`

---

## Agentes Operacionais (FASE 5)

### daily-briefing.js
**Quando usar:** No início do dia para planejar trabalho

**Comando:**
```bash
npm run daily
```

**O que faz:**
- Gera resumo diário completo
- Mostra status geral
- Lista incidentes recentes
- Identifica módulos instáveis
- Recomenda planos de trabalho

**Saída:**
- Summary em `.dev-agents/daily/daily-summary.md`
- History em `.dev-agents/daily/daily-history.jsonl`

---

### quality-gate.js
**Quando usar:** Antes de commit/deploy como validação final

**Comando:**
```bash
npm run gate
```

**O que faz:**
- Orquestra todas as checagens
- Aplica regras de qualidade
- Determina status final
- Bloqueia se necessário
- Recomenda ações

**Saída:**
- Result em `.dev-agents/quality-gates/gate-result.json`
- Relatório em `.dev-agents/quality-gates/quality-report.md`

---

### incident-inbox.js
**Quando usar:** Para triar incidentes e priorizar resolução

**Comando:**
```bash
npm run inbox
```

**O que faz:**
- Agrupa incidentes similares
- Calcula prioridade
- Triage por severidade e recorrência
- Gera ordem de resolução

**Saída:**
- Inbox em `.dev-agents/inbox/inbox.json`
- Triage report em `.dev-agents/inbox/triage-report.md`

---

## Fluxo de Decisão

```
Erro detectado?
├─ Sim → npm run prompt → Executar workflow sugerido
└─ Não → Continuar desenvolvimento

Antes de commit/deploy?
├─ Sim → npm run gate
│   ├─ Passed → Commit/Deploy
│   ├─ Warning → Revisar → Commit/Deploy
│   └─ Blocked → Resolver → Repetir
└─ Não → Continuar desenvolvimento
```

## Melhores Práticas

1. **Sempre rodar o Quality Gate antes de commit/deploy**
2. **Revisar o Daily Briefing no início do dia**
3. **Usar workflows sugeridos pelo sistema**
4. **Não ignorar warnings recorrentes**
5. **Manter o Incident Inbox atualizado**
6. **Documentar decisões importantes**
