# Agent Usage — Otica Agent Command Center

## Visão Geral

O Otica Agent Command Center é um sistema de agentes semi-automáticos para auxiliar no desenvolvimento diário do sistema Otica SaaS.

## Como Funciona

1. **Monitoramento**: Scripts monitoram logs do frontend e backend
2. **Detecção**: Agentes detectam erros, warnings e falhas
3. **Classificação**: Eventos são classificados por módulo e severidade
4. **Geração**: Prompts técnicos são gerados para o Windsurf
5. **Ação**: Você usa o Windsurf com workflows para corrigir

## Agentes Disponíveis

### Debug Agent
- Detecta erros de runtime, build e compilação
- Gera prompts para correção de erros
- Workflow: `fix-current-error`

### Code Review Agent
- Revisa alterações de código
- Identifica bugs e problemas de qualidade
- Workflow: `review-last-changes`

### Architecture Guardian
- Valida arquitetura do sistema
- Detecta violações de camadas
- Workflow: `architecture-check`

### Security Agent
- Valida autenticação e autorização
- Detecta tenant/branch leakage
- Workflow: `security-check`

### Business Rules Agent
- Valida regras de negócio críticas
- Detecta violações operacionais
- Workflow: `business-rules-check`

### Health Agent
- Roda validações de saúde
- Verifica typecheck, build, migrations
- Workflow: `health-check`

### Migration Agent
- Valida processos de migração
- Detecta problemas de integridade
- Workflow: `migration-check`

### Fiscal Agent
- Valida riscos fiscais
- Detecta problemas NFC-e/NF-e
- Workflow: `fiscal-check`

### Finance Agent
- Valida riscos financeiros
- Detecta problemas de billing
- Workflow: `finance-check`

## Como Usar

### Iniciar o Command Center

```bash
cd .dev-agents/scripts
node start-command-center.js
```

Isso vai:
- Iniciar monitoramento de logs
- Iniciar dashboard local
- Exibir instruções no terminal

### Monitorar Logs

Redirecione logs do frontend e backend para:
- Frontend: `.dev-agents/logs/frontend.log`
- Backend: `.dev-agents/logs/backend.log`

Exemplo:
```bash
npm run dev > .dev-agents/logs/frontend.log 2>&1
cd backend && dotnet run > ../.dev-agents/logs/backend.log 2>&1
```

### Usar no Windsurf

Quando um erro é detectado:
1. O agente gera um prompt em `.dev-agents/prompts/latest.md`
2. O agente gera um relatório em `.dev-agents/reports/latest-report.md`
3. O agente registra o evento em `.dev-agents/logs/events.jsonl`
4. O dashboard mostra o evento

No Windsurf:
1. Execute o workflow recomendado (ex: `/fix-current-error`)
2. O workflow vai ler o prompt gerado
3. Siga as instruções do workflow
4. Revise o diff antes de aplicar
5. Valide com typecheck/build

### Workflows Disponíveis

- `/fix-current-error` - Corrigir erro atual
- `/review-last-changes` - Revisar últimas alterações
- `/architecture-check` - Auditar arquitetura
- `/security-check` - Auditar segurança
- `/business-rules-check` - Auditar regras de negócio
- `/health-check` - Rodar verificação de saúde
- `/fiscal-check` - Auditar fiscal
- `/finance-check` - Auditar financeiro
- `/migration-check` - Auditar migração

## Dashboard

O dashboard local mostra:
- Status dos agentes
- Últimos eventos
- Severidade
- Módulo afetado
- Último prompt gerado
- Último relatório
- Workflow sugerido
- Contador de eventos por severidade

Abra em: http://localhost:8080

## Boas Práticas

- **Sempre revisar o prompt gerado** antes de executar
- **Sempre validar** com typecheck/build após correção
- **Sempre revisar o diff** antes de commitar
- **Usar workflows** em vez de prompts diretos
- **Manter o dashboard aberto** em outro monitor
- **Não confiar cegamente** nos agentes - eles são assistentes

## Limitações

- Agentes não alteram código automaticamente
- Requer aprovação humana para qualquer alteração
- Classificação pode não ser 100% precisa
- Alguns erros podem requerer análise manual
- Dashboard é local e não persiste estado

## Próximos Passos

Fase 1: Base de agentes, logs, prompts, workflows ✓
Fase 2: Dashboard local, classificação por módulo, histórico de eventos
Fase 3: Health check automatizado, review de alterações, security check
Fase 4: MCP customizado com comandos
Fase 5: Integração com Sentry, notificações, relatórios semanais
