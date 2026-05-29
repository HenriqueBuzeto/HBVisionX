---
description: Review Deploy Confidence Score
---

# Deploy Confidence Review

## Objetivo
Revisar o Deploy Confidence Score calculado pelo sistema e fornecer plano de ação.

## Passos

1. **Ler relatório de Deploy Confidence**
   - Execute: `npm run deploy:confidence`
   - Ou leia: `.dev-agents/reports/deploy-confidence.md`
   - Ou leia: `.dev-agents/snapshots/deploy-confidence.json`

2. **Analisar o Score**
   - Verifique o score total (0-100)
   - Identifique a classificação:
     - 90-100: excellent
     - 75-89: good
     - 60-74: caution
     - 40-59: risky
     - 0-39: blocked

3. **Revisar Fatores**
   - Analise cada fator avaliado:
     - Quality Gate (20%)
     - PreDeploy Check (15%)
     - Risk Score (15%)
     - Build Status (15%)
     - Recent Incidents (10%)
     - Regressions (10%)
     - Session Context (5%)
     - Fiscal Risk (5%)
     - Finance Risk (5%)
   - Identifique fatores com score < 50
   - Identifique fatores com impacto crítico

4. **Interpretar Riscos**
   - Fatores críticos (score < 50, impact: critical) bloqueiam deploy
   - Fatores negativos (score < 70) requerem atenção
   - Fatores médios (score < 85) podem ser melhorados
   - Fatores positivos (score >= 85) estão ok

5. **Gerar Plano de Ação**
   - Para cada fator crítico:
     - Descreva o problema
     - Sugira ação específica
     - Estime tempo de resolução
   - Para cada fator negativo:
     - Sugira melhoria
     - Priorize se impactar deploy

6. **Validações**
   - Não alterar código automaticamente
   - Não executar comandos destrutivos
   - Fornecer plano claro antes de qualquer ação
   - Considerar session context atual

7. **Sugestões de Workflow**
   - Se score < 40: não recomendar deploy
   - Se score 40-59: recomendar resolver críticos primeiro
   - Se score 60-74: recomendar revisar antes de deploy
   - Se score 75-89: deploy seguro com cautela
   - Se score 90-100: deploy seguro

## Saída Esperada

Plano estruturado com:
- Análise do score atual
- Lista de fatores críticos
- Ações recomendadas priorizadas
- Workflow sugerido
- Próximos passos claros
