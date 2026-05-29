# Operating Playbook — Otica Agent Command Center

## Rotina Diária de Engenharia

Este playbook descreve a rotina diária recomendada para usar o Otica Agent Command Center como ferramenta profissional de trabalho.

### Início do Dia

1. **Gerar Daily Dev Briefing**
   ```bash
   npm run daily
   ```
   
   Isso gera um resumo diário em `.dev-agents/daily/daily-summary.md` com:
   - Status geral do sistema
   - Incidentes recentes
   - Erros recorrentes
   - Módulos instáveis
   - Recomendações para o dia
   - Workflows sugeridos

2. **Abrir Dashboard**
   ```bash
   npm run dashboard
   ```
   
   Abra http://localhost:8080 para ver:
   - Status do sistema
   - Eventos recentes
   - Health dos agentes
   - Widgets de inteligência

3. **Revisar Incident Inbox**
   ```bash
   npm run inbox
   ```
   
   Isso gera `.dev-agents/inbox/triage-report.md` com:
   - Incidentes agrupados por similaridade
   - Prioridade de cada incidente
   - Ordem recomendada de resolução
   - Status de cada incidente (new, investigating, resolved, ignored)

4. **Planejar o Trabalho do Dia**
   
   Baseado no Daily Briefing e Incident Inbox:
   - Priorizar incidentes críticos
   - Focar em módulos instáveis
   - Executar workflows sugeridos
   - Planejar tarefas de desenvolvimento

### Durante o Desenvolvimento

1. **Monitorar Logs**
   ```bash
   npm run watch
   ```
   
   Isso monitora logs em tempo real e:
   - Detecta erros automaticamente
   - Classifica eventos
   - Atualiza analytics
   - Gera prompts quando necessário

2. **Usar Windsurf Workflows**
   
   Execute workflows recomendados pelo sistema:
   - `/daily-dev-briefing` - Revisar plano do dia
   - `/git-risk-review` - Revisar risco de alterações
   - `/saas-protection-check` - Verificar segurança
   - `/quality-gate-review` - Revisar bloqueios
   - `/incident-triage` - Triar incidentes

3. **Gerar Prompts Manualmente**
   ```bash
   npm run prompt "seu erro aqui"
   ```
   
   Quando encontrar um erro, gere um prompt para análise.

### Antes de Commit/Deploy

1. **Rodar Quality Gate**
   ```bash
   npm run gate
   ```
   
   Isso orquestra todas as checagens:
   - Git risk
   - Health check
   - Protection checks
   - Predeploy
   - Risk score
   - Architecture analysis
   
   Gera `.dev-agents/quality-gates/quality-report.md` com:
   - Status final (passed/warning/blocked)
   - Blockers (se houver)
   - Warnings (se houver)
   - Ações recomendadas
   - Workflows sugeridos

2. **Revisar Resultado**
   
   - Se **PASSED**: Prossiga com commit/deploy
   - Se **WARNING**: Revise warnings antes de prosseguir
   - Se **BLOCKED**: Resolva blockers antes de prosseguir

3. **Commit/Deploy**
   
   Se o Quality Gate passou:
   ```bash
   git commit -m "sua mensagem"
   git push
   # ou deploy
   ```

### Fim do Dia

1. **Revisar Progresso**
   - Verificar incidentes resolvidos
   - Verificar módulos estabilizados
   - Atualizar status de incidentes no inbox

2. **Preparar para o Próximo Dia**
   - Deixar sistema em estado consistente
   - Documentar decisões importantes
   - Planejar tarefas para amanhã

## Fluxo Resumido

```bash
# Começo do dia
npm run daily
npm run start
npm run inbox

# Durante desenvolvimento
npm run watch
# executar workflows sugeridos

# Antes de commit/deploy
npm run gate

# Se passed: commit/deploy
# Se warning: revisar
# Se blocked: resolver e repetir
```

## Quando Usar Cada Comando

| Comando | Quando Usar | O Que Faz |
|---------|------------|-----------|
| `npm run daily` | Início do dia | Gera resumo diário |
| `npm run inbox` | Início do dia | Triage incidentes |
| `npm run start` | Início do dia | Inicia monitoramento + dashboard |
| `npm run watch` | Durante desenvolvimento | Monitora logs em tempo real |
| `npm run prompt` | Ao encontrar erro | Gera prompt de análise |
| `npm run gate` | Antes de commit/deploy | Valida prontidão |
| `npm run dashboard` | Qualquer momento | Visualiza status do sistema |

## Status do Sistema

O dashboard mostra três estados principais:

- **Ready to Work**: Sistema saudável, pronto para desenvolvimento
- **Needs Attention**: Warnings presentes, revisar antes de prosseguir
- **Blocked**: Bloqueios críticos, resolver antes de continuar

## Boas Práticas

1. **Sempre rodar o Quality Gate antes de commit/deploy**
2. **Revisar o Daily Briefing no início do dia**
3. **Manter o Incident Inbox atualizado**
4. **Usar workflows sugeridos pelo sistema**
5. **Documentar decisões importantes**
6. **Não ignorar warnings recorrentes**
7. **Priorizar incidentes críticos**
8. **Revisar módulos instáveis regularmente**

## Troubleshooting

Se algo não funcionar:
- Verifique `.dev-agents/docs/troubleshooting.md`
- Revise logs em `.dev-agents/logs/`
- Execute `npm run health` para diagnosticar
- Execute workflows sugeridos pelo sistema

## Melhoria Contínua

O sistema aprende com:
- Eventos registrados
- Incidentes triados
- Workflows executados
- Decisões tomadas

Quanto mais você usar, mais inteligente o sistema ficará.
