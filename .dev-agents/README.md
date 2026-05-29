# Otica Agent Command Center

Sistema profissional de agentes semi-automáticos para auxiliar no desenvolvimento diário do sistema Otica SaaS ERP.

## Visão Geral

O Otica Agent Command Center é um **Sistema de Engenharia Assistida por IA** que monitora logs, detecta problemas, classificam eventos por módulo, correlaciona incidentes, calcula riscos, recomenda workflows automaticamente, e gera prompts técnicos prontos para o Windsurf/Cascade. O sistema NÃO altera código automaticamente - todas as alterações requerem aprovação humana.

**Princípios fundamentais:**
- Semi-automático: agentes detectam e sugerem, humanos aprovam
- Isolado: tudo fica em `.dev-agents/`, não altera código principal
- Backend-first: validações críticas sempre no backend
- Multi-tenant: respeita isolamento de tenant e branch
- RBAC: respeita perfis e permissões
- Audit logs: mantém rastro de ações críticas
- **Contextual Intelligence**: correlação de incidentes, detecção de regressão, análise de risco
- **Consciência Operacional**: entende padrões, prevê riscos, acompanha histórico

## Estrutura de Pastas

```
.dev-agents/
├── README.md                          # Este documento
├── config/
│   ├── agents.config.json            # Configuração dos agentes
│   ├── error-patterns.json           # Padrões de erro para classificação
│   └── modules.config.json           # Mapeamento de módulos críticos
├── intelligence/                      # 🧠 Camada de Inteligência Contextual
│   ├── incident-correlator.js        # Correlaciona incidentes e detecta padrões
│   ├── regression-detector.js        # Detecta regressões de erros e build
│   ├── architecture-analyzer.js      # Analisa arquitetura do código
│   ├── risk-score-engine.js          # Calcula score de risco do sistema
│   └── workflow-recommender.js      # Recomenda workflows automaticamente
├── git-intelligence/                  # 🔍 Inteligência Git (FASE 4)
│   ├── git-diff-analyzer.js          # Analisa git diff e identifica riscos
│   ├── git-log-correlator.js        # Correlaciona git log com incidentes
│   ├── changed-files-risk.js        # Calcula risco de arquivos alterados
│   └── commit-risk-summary.js       # Gera resumo de risco de commit
├── runtime/                           # ⚡ Inteligência Runtime (FASE 4)
│   ├── runtime-monitor.js            # Monitora métricas de runtime
│   ├── build-time-tracker.js        # Rastreia tempo de build
│   └── process-health.js            # Verifica saúde dos processos
├── protection/                        # 🛡️ Camada de Proteção SaaS (FASE 4)
│   ├── tenant-leakage-check.js      # Detecta vazamento de tenant
│   ├── rbac-check.js                # Verifica permissões RBAC
│   ├── dangerous-patterns-check.js  # Detecta padrões perigosos
│   ├── duplicate-logic-check.js     # Detecta lógica duplicada
│   └── race-condition-check.js      # Detecta riscos de race condition
├── pre-deploy/                        # 🚀 Agente Pré-Deploy (FASE 4)
│   ├── pre-deploy-check.js          # Orquestra checagens pré-deploy
│   ├── deployment-readiness-report.js # Gera relatório de prontidão
│   ├── env-vars-check.js            # Verifica variáveis de ambiente
│   └── migration-safety-check.js    # Verifica segurança de migrations
├── mcp/                               # 🔌 MCP Customizado (FASE 4)
│   ├── README.md                     # Documentação do MCP
│   ├── otica-agent-mcp.js           # Servidor MCP
│   └── tools.schema.json            # Schema de ferramentas MCP
├── daily/                             # 📅 Daily Dev Briefing (FASE 5)
│   ├── daily-briefing.js            # Gera resumo diário
│   ├── daily-summary.md             # Relatório diário
│   └── daily-history.jsonl          # Histórico diário
├── quality-gates/                     # 🚦 Quality Gate (FASE 5)
│   ├── quality-gate.js              # Orquestra quality gate
│   ├── gate-rules.json              # Regras do quality gate
│   ├── gate-result.json             # Resultado do quality gate
│   └── quality-report.md            # Relatório de qualidade
├── inbox/                            # 📬 Incident Inbox (FASE 5)
│   ├── incident-inbox.js            # Triage de incidentes
│   ├── inbox.json                   # Inbox de incidentes
│   └── triage-report.md             # Relatório de triagem
├── docs/                             # 📚 Documentação (FASE 5)
│   ├── operating-playbook.md        # Playbook operacional
│   ├── agent-routines.md            # Rotinas dos agentes
│   └── troubleshooting.md           # Troubleshooting
├── command/                          # 🖥️ Command Mode (FASE 6)
│   ├── command-mode.js              # Interface unificada
│   └── ai-cto-mode.js              # AI CTO summary
├── timeline/                         # 📊 Engineering Timeline (FASE 6)
│   ├── engineering-timeline.js      # Histórico operacional
│   ├── timeline-report.md           # Relatório timeline
│   └── timeline.jsonl              # Histórico timeline
├── analytics/                         # 📈 Engineering Analytics (FASE 6)
│   ├── engineering-analytics.js    # Métricas de engenharia
│   ├── noise-reduction.js           # Sistema de redução de ruído
│   └── engineering/                 # Analytics específicos
├── policies/                         # 📋 Team Policies (FASE 6)
│   ├── deployment-policy.md        # Política de deploy
│   ├── security-policy.md          # Política de segurança
│   └── fiscal-safety-policy.md      # Política fiscal
├── analytics/                         # 📊 Dados Analíticos
│   ├── incident-history.json         # Histórico de incidentes
│   ├── module-health.json            # Saúde dos módulos
│   ├── recurring-errors.json         # Erros recorrentes
│   ├── risk-scores.json              # Histórico de scores de risco
│   ├── regression-history.json      # Histórico de regressões
│   └── workflow-history.json        # Histórico de workflows recomendados
├── snapshots/                         # 📸 Snapshots do Estado do Sistema
│   ├── last-build-status.json        # Último status do build
│   ├── last-health-check.json        # Último health check
│   ├── last-risk-analysis.json       # Última análise de risco
│   └── last-architecture-analysis.json # Última análise de arquitetura
├── logs/
│   ├── frontend.log                  # Logs do frontend (redirecionado)
│   ├── backend.log                   # Logs do backend (redirecionado)
│   ├── agents.log                    # Logs dos agentes
│   └── events.jsonl                  # Eventos em formato JSON Lines
├── agents/
│   ├── debug-agent.md                # Agente de debug
│   ├── code-review-agent.md          # Agente de code review
│   ├── architecture-guardian.md     # Agente guardião da arquitetura
│   ├── security-agent.md             # Agente de segurança
│   ├── business-rules-agent.md       # Agente de regras de negócio
│   ├── health-agent.md               # Agente de saúde do sistema
│   ├── migration-agent.md            # Agente de migração
│   ├── fiscal-agent.md               # Agente fiscal
│   └── finance-agent.md              # Agente financeiro
├── prompts/
│   ├── latest.md                     # Último prompt gerado
│   ├── generated/                    # Prompts gerados (histórico)
│   └── templates/
│       ├── fix-error.md              # Template para correção de erro
│       ├── review-code.md            # Template para review de código
│       ├── architecture-review.md    # Template para review de arquitetura
│       ├── security-review.md        # Template para review de segurança
│       ├── business-rule-check.md     # Template para check de regras
│       ├── health-check.md           # Template para health check
│       ├── fiscal-check.md           # Template para check fiscal
│       ├── finance-check.md          # Template para check financeiro
│       └── migration-check.md       # Template para check de migração
├── reports/
│   ├── latest-report.md              # Último relatório gerado
│   └── history/                      # Histórico de relatórios
├── memory/
│   ├── agent-memory.json             # Memória dos agentes
│   ├── decisions.jsonl               # Decisões tomadas
│   └── incidents.jsonl               # Incidentes registrados
├── scripts/
│   ├── write-event.js               # Escrever eventos em events.jsonl
│   ├── classify-event.js            # Classificar eventos
│   ├── generate-prompt.js            # Gerar prompts a partir de erros
│   ├── watch-logs.js                # Monitorar logs em tempo real
│   ├── run-health-check.js           # Rodar verificações de saúde
│   ├── simulate-error.js             # Simular erros para teste
│   └── start-command-center.js       # Iniciar o Command Center
└── dashboard/
    ├── package.json                  # Configuração do dashboard
    ├── index.html                    # Página principal do dashboard (SOC/NOC aesthetic)
    └── src/
        ├── main.js                   # Lógica do dashboard com integração de inteligência
        └── styles.css                # Estilos do dashboard
└── dashboard-next/                   # 🚀 Dashboard Next.js Premium (FASE 7)
    ├── app/                         # Next.js App Router
    │   ├── api/                    # API routes internas
    │   │   ├── overview/           # Overview endpoint
    │   │   ├── events/             # Events endpoint
    │   │   ├── quality-gate/       # Quality gate endpoint
    │   │   ├── incidents/          # Incidents endpoint
    │   │   ├── timeline/           # Timeline endpoint
    │   │   └── reports/            # Reports endpoint
    │   ├── globals.css             # Estilos globais
    │   ├── layout.tsx              # Layout raiz
    │   └── page.tsx                # Página principal
    ├── components/                 # React components
    │   ├── Topbar.tsx              # Barra superior
    │   ├── KPICards.tsx            # Cards de KPI
    │   ├── RiskHeatmap.tsx         # Heatmap de risco
    │   ├── IncidentTimeline.tsx    # Timeline de incidentes
    │   ├── IncidentInbox.tsx       # Inbox de incidentes
    │   ├── AICTOSummary.tsx        # AI CTO Summary
    │   ├── QualityGatePanel.tsx    # Painel Quality Gate
    │   ├── GitDeployPanel.tsx      # Painel Git/Deploy
    │   └── OperationalStream.tsx   # Stream operacional
    ├── lib/                        # Utilitários
    │   └── utils.ts                # Funções utilitárias
    ├── package.json                # Dependências Next.js
    ├── tsconfig.json               # Config TypeScript
    ├── tailwind.config.ts          # Config Tailwind
    └── next.config.mjs             # Config Next.js
```

## Agentes

### 1. Debug Agent 🐛

**Objetivo:** Detectar erros em logs, classificar a causa provável e gerar prompts técnicos prontos para correção.

**Quando usar:**
- Erros de runtime (JavaScript, TypeScript, .NET)
- Erros de compilação
- Erros de build
- Exceções não tratadas
- Timeout e falhas de conexão

**Riscos que detecta:**
- Erros que quebram o fluxo principal
- Erros que causam rollback de transações
- Erros que expõem informações sensíveis
- Erros que causam loops infinitos
- Erros de memory leak

**Workflow recomendado:** `/fix-current-error`

**Saída esperada:** Causa raiz identificada, arquivos afetados, correção aplicada, comando de validação executado, riscos restantes.

---

### 2. Code Review Agent 📝

**Objetivo:** Revisar as últimas alterações de código para identificar bugs, quebras de padrão, problemas de tipagem e inconsistências.

**Quando usar:**
- Após commits significativos
- Antes de merge em branches críticos
- Quando houver mudanças em módulos sensíveis
- Periodicamente para revisão de qualidade

**Riscos que detecta:**
- Tipos incorretos ou ausentes
- Variáveis não utilizadas
- Código duplicado
- Violação de SOLID principles
- Nomes confusos
- Comentários desatualizados
- Magic numbers sem explicação
- Tratamento de erro inadequado
- Performance issues (N+1 queries, loops ineficientes)

**Workflow recomendado:** `/review-last-changes`

**Saída esperada:** Lista de problemas encontrados, severidade de cada problema, sugestões de correção, arquivos que precisam de atenção, impacto no sistema.

---

### 3. Architecture Guardian 🏗️

**Objetivo:** Garantir que a arquitetura do sistema não seja quebrada, mantendo a separação de responsabilidades e os padrões estabelecidos.

**Quando usar:**
- Alterações em controllers
- Criação de novos serviços
- Mudanças na estrutura de pastas
- Adição de novas camadas
- Refatorações estruturais

**Riscos que detecta:**
- Lógica de negócio no controller
- Lógica de negócio no frontend que deveria estar no backend
- Service fazendo trabalho de repository
- Controller sem service adequado
- Duplicação perigosa de lógica
- Violação de camadas (UI chamando diretamente repository)
- Frontend tomando decisão fiscal/financeira
- Backend retornando dados não filtrados por tenant

**Workflow recomendado:** `/architecture-check`

**Saída esperada:** Violações de arquitetura encontradas, camadas afetadas, sugestão de reestruturação, impacto no sistema, passos para correção.

---

### 4. Security Agent 🔒

**Objetivo:** Validar autenticação, autorização e proteção de dados para garantir segurança do sistema multi-tenant.

**Quando usar:**
- Criação de novos endpoints
- Alterações em autenticação/autorização
- Mudanças em filtros de tenant/branch
- Acesso a dados sensíveis
- Integrações externas

**Riscos que detecta:**
- Endpoints sem autenticação
- Endpoints sem autorização adequada
- Tenant leakage (dados de um tenant acessíveis por outro)
- Branch leakage (dados de uma filial acessíveis por outra)
- Dados sensíveis expostos em logs
- Dados sensíveis retornados sem necessidade
- SQL injection
- XSS vulnerabilities
- CSRF protection ausente
- Headers de segurança ausentes
- Secrets hardcodeados

**Workflow recomendado:** `/security-check`

**Saída esperada:** Vulnerabilidades encontradas, severidade (critical/high/medium/low), endpoints afetados, sugestões de correção, impacto na segurança.

---

### 5. Business Rules Agent 💼

**Objetivo:** Validar regras de negócio críticas do sistema para prevenir erros operacionais e financeiros.

**Quando usar:**
- Alterações no PDV
- Mudanças em vendas/pagamentos
- Alterações em clientes/convênios
- Mudanças em estoque
- Alterações em comissões/descontos

**Riscos que detecta:**
- Venda sem caixa aberto
- Pagamento divergente do valor total
- Cliente bloqueado sendo atendido
- Convênio inválido ou expirado
- Estoque inconsistente (negativo ou desatualizado)
- Comissão duplicada
- Desconto sem aprovação quando requerida
- Preço de venda abaixo do custo
- Produto sem cadastro completo
- Venda de produto inativo

**Workflow recomendado:** `/business-rules-check`

**Saída esperada:** Regras violadas encontradas, impacto no negócio, validações que precisam ser adicionadas, arquivos que precisam de alteração, riscos operacionais.

---

### 6. Health Agent 💚

**Objetivo:** Rodar ou orientar validações de saúde do sistema para garantir que tudo está funcionando corretamente.

**Quando usar:**
- Antes de deploy
- Após alterações significativas
- Periodicamente para monitoramento
- Quando há comportamento estranho

**Riscos que detecta:**
- Erros de typecheck TypeScript
- Erros de build frontend
- Erros de build backend (.NET)
- Migrations pendentes
- Rotas quebradas (404)
- Proxies quebrados
- Dependências desatualizadas
- Testes falhando
- Performance degradation

**Workflow recomendado:** `/health-check`

**Saída esperada:** Status de cada verificação, erros encontrados, comandos executados, recomendações, score de saúde geral.

---

### 7. Migration Agent 🔄

**Objetivo:** Validar processos de migração e importação de dados para garantir integridade e consistência.

**Quando usar:**
- Criação de novos jobs de migração
- Alterações em mapeamentos
- Importação de dados de sistemas legados
- Alterações em staging tables
- Processos de deduplicação

**Riscos que detecta:**
- Duplicidade de dados
- Staging inválido ou incompleto
- Dados sem vínculo (orphan records)
- Importação não idempotente
- Erro em customer/supplier/product mapping
- Perda de dados durante importação
- Dados corrompidos
- Mapeamentos inconsistentes
- Validação ausente
- Rollback não configurado

**Workflow recomendado:** `/migration-check`

**Saída esperada:** Problemas de integridade encontrados, riscos de perda de dados, validações que precisam ser adicionadas, mapeamentos que precisam correção, recomendações de segurança.

---

### 8. Fiscal Agent 📋

**Objetivo:** Validar riscos fiscais relacionados a emissão de NFC-e, NF-e e integração com SEFAZ/Focus.

**Quando usar:**
- Alterações em emissão fiscal
- Mudanças em integração SEFAZ/Focus
- Alterações em produtos fiscais
- Mudanças em pagamentos fiscais
- Alterações em CSC/CNPJ

**Riscos que detecta:**
- Emissão sem série/número configurado
- CSC ausente ou expirado
- Provider não configurado
- Produto sem NCM/CFOP
- Pagamento inválido para NFC-e/NF-e
- Erro de comunicação com Focus/Sefaz
- XML/DANFE inválido
- Rejeição da SEFAZ não tratada
- Cancelamento sem autorização
- Inutilização de faixa sem validação

**Workflow recomendado:** `/fiscal-check`

**Saída esperada:** Riscos fiscais encontrados, severidade (critical/high/medium), configurações que precisam ajuste, validações que precisam ser adicionadas, impacto na conformidade fiscal.

---

### 9. Finance Agent 💰

**Objetivo:** Validar riscos financeiros relacionados a assinaturas, pagamentos, mensalidades e integração com Asaas.

**Quando usar:**
- Alterações em billing/assinaturas
- Mudanças em integração Asaas
- Alterações em trial/grace period
- Mudanças em suspensão/bloqueio
- Alterações em webhooks financeiros

**Riscos que detecta:**
- Mensalidade vencida não processada
- Trial expirado sem ação
- Grace period não respeitado
- Bloqueio por inadimplência não aplicado
- Webhook Asaas não tratado
- Cobrança duplicada
- Competência duplicada
- Refund não processado
- Plano alterado sem cálculo de diferença
- Pagamento confirmado sem ativar serviço

**Workflow recomendado:** `/finance-check`

**Saída esperada:** Riscos financeiros encontrados, severidade (critical/high/medium), processos que precisam ajuste, validações que precisam ser adicionadas, impacto no fluxo de receita.

---

## 🧠 Camada de Inteligência Contextual (FASE 3)

### Visão Geral

A camada de inteligência contextual transforma o sistema de monitoramento simples em um **Sistema de Engenharia Assistida** capaz de:

- **Correlacionar incidentes**: detectar erros repetidos, módulos instáveis, relação entre frontend/backend/fiscal
- **Detectar regressão**: identificar erros que voltaram após correção, builds que começaram a falhar
- **Analisar arquitetura**: detectar controllers grandes, lógica de negócio em frontend, duplicação de código
- **Calcular risco**: score de sistema baseado em módulo afetado, severidade, frequência, riscos críticos
- **Recomendar workflows**: escolher automaticamente o workflow Windsurf mais adequado

### Módulos de Inteligência

#### 1. Incident Correlator (`incident-correlator.js`)

Detecta:
- Erros repetidos (3+ ocorrências)
- Módulos instáveis (5+ erros)
- Padrões de erro após alterações recentes
- Relação entre frontend, backend e fiscal

**Uso:**
```bash
node .dev-agents/intelligence/incident-correlator.js --analyze
```

**Saída:**
- Correlação de incidentes
- Erros recorrentes detectados
- Módulos instáveis identificados
- Dados salvos em `analytics/incident-history.json` e `analytics/recurring-errors.json`

#### 2. Regression Detector (`regression-detector.js`)

Detecta:
- Erros que voltaram após já terem sido corrigidos
- Builds que começaram a falhar após serem bem-sucedidos
- Endpoints que voltaram a quebrar

**Uso:**
```bash
node .dev-agents/intelligence/regression-detector.js --check-build
```

**Saída:**
- Regressões detectadas
- Dados salvos em `analytics/regression-history.json`
- Snapshots em `snapshots/last-build-status.json`

#### 3. Architecture Analyzer (`architecture-analyzer.js`)

Analisa:
- Controllers grandes (>300 linhas ou >10 métodos)
- Lógica de negócio em controllers
- Duplicação de lógica
- Services faltando
- Lógica de negócio no frontend (proibido)
- Acoplamento excessivo

**Uso:**
```bash
node .dev-agents/intelligence/architecture-analyzer.js --analyze
```

**Saída:**
- Score de risco arquitetural
- Lista de violações
- Snapshot em `snapshots/last-architecture-analysis.json`

#### 4. Risk Score Engine (`risk-score-engine.js`)

Calcula score de risco baseado em:
- **Módulo afetado**: Fiscal/Financeiro/RBAC/MultiTenant = risco alto
- **Severidade**: critical (30), high (20), medium (10), low (5)
- **Frequência**: first (0), recurring (15), frequent (25)
- **Riscos críticos**: tenant leakage (50), RBAC issue (40), fiscal issue (45), etc.

**Níveis de risco:**
- **Critical** (70-100): Ação imediata necessária
- **High** (50-69): Alta prioridade
- **Medium** (30-49): Monitorar
- **Low** (0-29): Aceitável

**Uso:**
```bash
node .dev-agents/intelligence/risk-score-engine.js --analyze
node .dev-agents/intelligence/risk-score-engine.js --trend
```

**Saída:**
- Score atual (0-100)
- Nível de risco
- Trend (increasing/stable/decreasing)
- Dados salvos em `analytics/risk-scores.json`
- Snapshot em `snapshots/last-risk-analysis.json`

#### 5. Workflow Recommender (`workflow-recommender.js`)

Recomenda automaticamente o workflow Windsurf adequado baseado em:
- Triggers no erro (tenant, branch, fiscal, financeiro, etc.)
- Módulo afetado
- Score de risco
- Histórico de workflows usados

**Workflows disponíveis:**
- `/fix-current-error` - Erros de runtime/build
- `/security-check` - RBAC, tenant, branch
- `/fiscal-check` - NFC-e, NF-e, SEFAZ
- `/finance-check` - Pagamentos, billing, Asaas
- `/architecture-check` - Arquitetura
- `/business-rules-check` - PDV, descontos, estoque
- `/migration-check` - Migração de dados
- `/health-check` - Typecheck, build
- `/review-last-changes` - Default

**Uso:**
```bash
node .dev-agents/intelligence/workflow-recommender.js --analyze
node .dev-agents/intelligence/workflow-recommender.js --stats
```

**Saída:**
- Workflow recomendado com confidence score
- Razão da recomendação
- Dados salvos em `analytics/workflow-history.json`

### Dashboard Evoluído

O dashboard agora inclui:

**Risk Banner:**
- Score de risco do sistema (0-100)
- Nível de risco com indicador visual
- Trend (increasing/stable/decreasing)

**Intelligence Widgets:**
- 📊 Risk Heatmap - Saúde dos módulos visual
- 🏥 Module Health - Detalhes por módulo
- 📈 Incident Timeline - Timeline de incidentes
- 🔄 Recurring Errors - Erros que se repetem

**Intelligence Status:**
- Correlation: Active/Idle
- Regression: Monitoring
- Architecture: Idle

**Estilo SOC/NOC:**
- Dark premium aesthetic
- Terminal engineering style
- Animações leves
- Auto-refresh a cada 3 segundos

### Integração com Scripts Existentes

Os scripts existentes agora utilizam a camada de inteligência:

**`generate-prompt.js`:**
- Usa workflow-recommender para sugerir workflow
- Usa risk-score-engine para calcular risco do erro
- Salva análise em analytics

**`watch-logs.js`:**
- Chama incident-correlator após detectar erro
- Chama risk-score-engine para calcular risco
- Atualiza analytics em tempo real

**`start-command-center.js`:**
- Inicia todos os módulos de inteligência
- Exibe status da camada de inteligência
- Integra com dashboard evoluido

---

## Rotina Diária Recomendada

### Início do Dia

```bash
# 1. Gerar Daily Dev Briefing
npm run daily

# 2. Abrir dashboard
npm run dashboard

# 3. Revisar Incident Inbox
npm run inbox

# 4. Planejar trabalho do dia
```

### Durante Desenvolvimento

```bash
# Monitorar logs
npm run watch

# Executar workflows sugeridos
```

### Antes de Commit/Deploy

```bash
# 1. Verificar risco de commit
npm run git:summary

# 2. Rodar checagens de proteção
npm run protect

# 3. Rodar Quality Gate
npm run gate

# 4. Se passed: commit/deploy
# Se warning: revisar
# Se blocked: resolver e repetir
```

### Fim do Dia

```bash
# Revisar progresso
# Atualizar status de incidentes
# Planejar tarefas para amanhã
```

## Como Iniciar (FASE 7 - Dashboard Next.js Premium)

### Pré-requisitos

- Node.js instalado (v14+)
- Python instalado (para o dashboard HTML)
- Sistema Otica SaaS rodando
- Git instalado (para Git Intelligence)

### Início Rápido (FASE 7 - Dashboard Next.js Premium)

A forma mais moderna de usar o Otica Agent Command Center:

```bash
# Instalar dependências do dashboard Next.js
cd .dev-agents/dashboard-next
npm install

# Abrir Dashboard Next.js Premium
npm run dashboard:next
```

Isso abrirá o dashboard premium em http://localhost:3010 com:
- Interface moderna em Next.js + TypeScript + Tailwind
- Auto-refresh a cada 5 segundos
- Componentes reativos e interativos
- Design premium estilo Linear/Vercel/Datadog

### Início Rápido (FASE 6 - Command Mode - Fallback)

A forma tradicional de usar o Otica Agent Command Center:

```bash
# Abrir Command Mode (interface unificada)
npm run command
```

Isso abrirá um menu interativo com todas as opções disponíveis.

### Início Rápido (FASE 1-5 - Dashboard HTML - Fallback)

A forma clássica de usar o Otica Agent Command Center:

```bash
# Abrir Dashboard HTML
npm run dashboard
```

Isso abrirá o dashboard HTML em http://localhost:8080.

### Fluxo Diário Simplificado

```bash
# Começo do dia
npm run command
# [1] Daily Briefing
# [2] Incident Inbox

# Durante desenvolvimento
npm run command
# [3] Health Check (quando necessário)
# [7] Runtime Status (quando necessário)

# Antes de commit/deploy
npm run command
# [4] Quality Gate

# Decisão executiva
npm run cto

# Fim do dia
npm run command
# [3] Engineering Timeline
```

### Comandos Individuais (FASE 6)

```bash
# Engineering OS
npm run command           # Command Mode (interface unificada)
npm run cto               # AI CTO executive summary
npm run timeline          # Engineering Timeline
```

### Comandos Individuais (FASE 5)

```bash
# Daily Operations
npm run daily             # Gerar Daily Dev Briefing
npm run gate              # Rodar Quality Gate
npm run inbox             # Triage Incident Inbox
```

### Comandos Individuais (FASE 4)

```bash
# Git Intelligence
npm run git:diff          # Analisar git diff
npm run git:risk          # Calcular risco de arquivos alterados
npm run git:summary       # Gerar resumo de risco de commit
npm run git:log           # Correlacionar git log com incidentes

# Runtime Intelligence
npm run runtime           # Monitorar métricas de runtime
npm run build:track      # Verificar estatísticas de build
npm run process           # Verificar saúde dos processos

# SaaS Protection
npm run protect           # Rodar checagens de proteção principais
npm run protect:all       # Rodar todas as checagens de proteção

# Pre-Deploy
npm run predeploy         # Rodar checagem pré-deploy completa
npm run deploy:report     # Gerar relatório de prontidão
npm run env:check         # Verificar variáveis de ambiente
npm run migration:check   # Verificar segurança de migrations
```

### Comandos Individuais (FASE 3)

```bash
# Inteligência Contextual
npm run intel:correlate    # Correlacionar incidentes
npm run intel:regression   # Detectar regressões
npm run intel:architecture # Analisar arquitetura
npm run intel:risk        # Calcular risco
npm run intel:workflow    # Recomendar workflow
```

### Comandos Individuais (FASE 1-2)

```bash
# Scripts básicos
npm run start              # Iniciar Command Center completo
npm run watch              # Monitorar logs em tempo real
npm run prompt             # Gerar prompt manualmente
npm run health             # Rodar health check
npm run dashboard          # Iniciar dashboard
```

Todos os scripts podem ser executados a partir da raiz do projeto:

```bash
# Simular erros para teste
npm run simulate-error -- 5

# Gerar prompt manualmente
npm run prompt "TypeError: Cannot read property 'x' of undefined"

# Rodar health check
npm run health

# Iniciar Command Center completo (monitoramento + dashboard)
npm run start

# Apenas monitorar logs
npm run watch

# Apenas iniciar dashboard
npm run dashboard
```

#### Git Intelligence (FASE 4)

```bash
npm run git:diff          # Analisar git diff
npm run git:risk          # Calcular risco de arquivos alterados
npm run git:summary       # Gerar resumo de risco de commit
npm run git:log           # Correlacionar git log com incidentes
```

#### Runtime Intelligence (FASE 4)

```bash
npm run runtime           # Monitorar métricas de runtime
npm run build:track      # Verificar estatísticas de build
npm run process           # Verificar saúde dos processos
```

#### SaaS Protection (FASE 4)

```bash
npm run protect           # Rodar checagens de proteção principais
npm run protect:all       # Rodar todas as checagens de proteção
```

#### Pre-Deploy (FASE 4)

```bash
npm run predeploy         # Rodar checagem pré-deploy completa
npm run deploy:report     # Gerar relatório de prontidão
npm run env:check         # Verificar variáveis de ambiente
npm run migration:check   # Verificar segurança de migrations
```

#### Daily Operations (FASE 5)

```bash
npm run daily             # Gerar Daily Dev Briefing
npm run gate              # Rodar Quality Gate
npm run inbox             # Triage Incident Inbox
```

#### Engineering OS (FASE 6)

```bash
npm run command           # Abrir Command Mode (interface unificada)
npm run cto               # Gerar AI CTO executive summary
npm run timeline          # Ver Engineering Timeline
```

### Fluxo Recomendado Antes de Commit/Deploy

Antes de fazer commit ou deploy, rode:

```bash
# 1. Verificar risco de commit
npm run git:summary

# 2. Rodar checagens de proteção
npm run protect

# 3. Rodar checagem pré-deploy completa
npm run predeploy

# 4. Se tudo estiver OK, prossiga com commit/deploy
# Se houver blockers, resolva antes de prosseguir
```

### Passo 1: Simular Erros (Teste)

Para testar o sistema sem quebrar o código real:

```bash
# Simular 5 erros aleatórios
node .dev-agents/scripts/simulate-error.js 5

# Ou usando npm
npm run simulate-error -- 10
```

Isso gera erros fake em `frontend.log` e `backend.log`.

### Passo 2: Gerar Prompt Manualmente

Se você já tem um erro e quer gerar um prompt:

```bash
node .dev-agents/scripts/generate-prompt.js "Seu erro aqui"

# Ou usando npm
npm run prompt "Seu erro aqui"
```

O prompt será salvo em `.dev-agents/prompts/latest.md` e o relatório em `.dev-agents/reports/latest-report.md`.

### Passo 3: Iniciar o Command Center

Para iniciar o monitoramento e dashboard:

```bash
# Usando npm
npm run start

# Ou diretamente
node .dev-agents/scripts/start-command-center.js
```

Isso vai:
- Iniciar monitoramento de logs em tempo real
- Iniciar o dashboard local (porta 8080, ou 8081, 8082, 8083 se 8080 estiver ocupada)
- Exibir instruções e URLs no terminal

### Passo 4: Abrir o Dashboard

Abra a URL exibida no terminal (ex: http://localhost:8080) no navegador. Deixe aberto em outro monitor para acompanhar:

- Status dos agentes (Active/Idle)
- Últimos eventos com badges de severidade
- Tabela de eventos recentes
- Último prompt gerado
- Workflow recomendado
- Estatísticas por severidade
- Último erro detectado

O dashboard atualiza automaticamente a cada 3 segundos.

### Passo 5: Usar Workflow no Windsurf

Quando um erro é detectado:

1. O agente gera um prompt em `.dev-agents/prompts/latest.md`
2. O agente gera um relatório em `.dev-agents/reports/latest-report.md`
3. O dashboard mostra o evento

No Windsurf, execute o workflow recomendado:

```
/fix-current-error
```

O workflow vai:
1. Ler o prompt gerado
2. Analisar o erro
3. Identificar causa raiz
4. Localizar arquivos relacionados
5. Explicar plano de correção
6. Aplicar correção
7. Rodar validação
8. Entregar resumo final

### Passo 6: Redirecionar Logs (Produção)

Quando estiver pronto para monitorar logs reais:

```bash
# Terminal 1 - Frontend
npm run dev > .dev-agents/logs/frontend.log 2>&1

# Terminal 2 - Backend
cd backend
dotnet run > ../.dev-agents/logs/backend.log 2>&1
```

## Como Usar no Windsurf

### Quando um Erro é Detectado

1. O agente detecta o erro nos logs
2. O agente classifica o evento (agente, severidade, módulo)
3. O agente gera um prompt em `.dev-agents/prompts/latest.md`
4. O agente gera um relatório em `.dev-agents/reports/latest-report.md`
5. O agente registra o evento em `.dev-agents/logs/events.jsonl`
6. O dashboard mostra o evento em tempo real

### Executar Workflow Recomendado

No Windsurf, execute o workflow recomendado:

```
/fix-current-error
```

O workflow vai:
1. Ler o prompt gerado
2. Analisar o erro
3. Identificar causa raiz
4. Localizar arquivos relacionados
5. Explicar plano de correção
6. Aplicar correção
7. Rodar validação
8. Entregar resumo final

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

## Scripts Individuais

Todos os scripts podem ser executados a partir da raiz do projeto usando `node .dev-agents/scripts/<script>.js` ou via npm scripts.

### simulate-error.js

Simular erros fake para teste:

```bash
# Simular 5 erros
node .dev-agents/scripts/simulate-error.js 5

# Simular 10 erros
node .dev-agents/scripts/simulate-error.js 10

# Via npm
npm run simulate-error -- 5
```

### write-event.js

Escrever eventos manualmente em events.jsonl:

```bash
node .dev-agents/scripts/write-event.js <agent> <severity> <module> <message> [source]

# Exemplo
node .dev-agents/scripts/write-event.js debug critical Fiscal "Erro preflight detectado" backend.log

# Via npm
npm run write-event debug critical Fiscal "Erro preflight detectado" backend.log
```

### classify-event.js

Classificar um texto de erro:

```bash
node .dev-agents/scripts/classify-event.js <error-text>

# Exemplo
node .dev-agents/scripts/classify-event.js "TypeError: Cannot read property 'x' of undefined"

# Via npm
npm run classify "TypeError: Cannot read property 'x' of undefined"
```

### generate-prompt.js

Gerar prompt a partir de erro:

```bash
node .dev-agents/scripts/generate-prompt.js <error-log> [source]

# Exemplo
node .dev-agents/scripts/generate-prompt.js "Error: Network request failed"

# Via npm
npm run prompt "Error: Network request failed"
```

### watch-logs.js

Monitorar logs em tempo real (já é chamado pelo start-command-center.js):

```bash
node .dev-agents/scripts/watch-logs.js

# Via npm
npm run watch
```

### run-health-check.js

Rodar verificações de saúde:

```bash
node .dev-agents/scripts/run-health-check.js

# Via npm
npm run health
```

### start-command-center.js

Iniciar tudo (monitoramento + dashboard):

```bash
node .dev-agents/scripts/start-command-center.js

# Via npm
npm run start
```

## Windsurf Rules

O sistema inclui regras do Windsurf em `.windsurf/rules/`:

- **otica-architecture.md** - Visão do projeto, stack, padrões obrigatórios, módulos críticos
- **safe-fix-policy.md** - Correção mínima, diagnóstico antes de edição, validação depois
- **no-dangerous-actions.md** - Ações proibidas (apagar tabelas, remover autenticação, etc.)
- **agent-usage.md** - Como usar os agentes e workflows

## Boas Práticas

1. **Sempre revisar o prompt gerado** antes de executar
2. **Sempre validar** com typecheck/build após correção
3. **Sempre revisar o diff** antes de commitar
4. **Usar workflows** em vez de prompts diretos
5. **Manter o dashboard aberto** em outro monitor
6. **Não confiar cegamente** nos agentes - eles são assistentes
7. **Ler as regras** do Windsurf antes de fazer alterações
8. **Respeitar multi-tenant** em todas as alterações
9. **Manter RBAC** em todos os endpoints
10. **Preservar audit logs** para ações críticas

## Limitações

- Agentes não alteram código automaticamente
- Requer aprovação humana para qualquer alteração
- Classificação pode não ser 100% precisa
- Alguns erros podem requerer análise manual
- Dashboard é local e não persiste estado entre sessões
- Scripts requerem Node.js e Python
- Monitoramento de logs requer redirecionamento manual

## Roadmap

### Fase 1 ✅ (Concluída)
- ✅ Base de agentes
- ✅ Logs
- ✅ Prompts
- ✅ Workflows
- ✅ Dashboard local

### Fase 2 ✅ (Concluída)
- ✅ Classificação por módulo aprimorada
- ✅ Histórico de eventos persistente
- ✅ Memória dos agentes
- ✅ Decisões registradas
- ✅ Refinamento de scripts
- ✅ Testes de validação

### Fase 3 ✅ (Concluída)
- ✅ Inteligência Contextual
  - ✅ Correlação de incidentes
  - ✅ Detecção de regressão
  - ✅ Análise de arquitetura
  - ✅ Engine de score de risco
  - ✅ Recomendação automática de workflows
- ✅ Dashboard Evoluído
  - ✅ SOC/NOC aesthetic
  - ✅ Widgets de inteligência
  - ✅ Risk banner com trend
  - ✅ Timeline de incidentes
- ✅ Analytics & Memória
  - ✅ Histórico de incidentes
  - ✅ Saúde dos módulos
  - ✅ Erros recorrentes
  - ✅ Scores de risco

### Fase 4 ✅ (Concluída)
- **Git Intelligence**
  - ✅ Análise de git diff
  - ✅ Correlação git log ↔ incidentes
  - ✅ Score de risco de arquivos alterados
  - ✅ Resumo de risco de commit
- **Runtime Intelligence**
  - ✅ Monitoramento de métricas de runtime
  - ✅ Rastreamento de tempo de build
  - ✅ Verificação de saúde de processos
- **SaaS Protection Layer**
  - ✅ Detecção de vazamento de tenant
  - ✅ Verificação RBAC
  - ✅ Detecção de padrões perigosos
  - ✅ Detecção de lógica duplicada
  - ✅ Detecção de riscos de race condition
- **Pre-Deploy Agent**
  - ✅ Orquestração de checagens pré-deploy
  - ✅ Relatório de prontidão de deployment
  - ✅ Verificação de variáveis de ambiente
  - ✅ Verificação de segurança de migrations
- **MCP Customizado**
  - ✅ Estrutura base do servidor MCP
  - ✅ Schema de ferramentas
  - ✅ Documentação completa

### Fase 5 (Planejada)
- Git Intelligence
  - Leitura de git diff
  - Leitura de git log
  - Correlação erro ↔ commit
  - "Erro começou após commit X"
- Runtime Intelligence
  - Monitoramento de memória
  - Monitoramento de CPU
  - Build time tracking
  - Detecção de lentidão
- SaaS Protection Layer
  - Detecção de loops infinitos
  - Detecção de duplicidade
  - Detecção de race conditions
  - Detecção de inconsistência tenant
- MCP Customizado
  - Comando `get_latest_error`
  - Comando `get_agent_events`
  - Comando `run_health_check`
  - Comando `get_last_report`
  - Comando `get_risk_score`

### Fase 5 (Planejada)
- Pre-deploy AI
  - Workflow `/pre-deploy-check`
  - Validação de build
  - Validação de migrations
  - Validação de RBAC
  - Validação fiscal
  - Validação de env vars
  - Validação de proxies
  - Validação de routes
  - Validação de provider configs
- Production Assistant
  - Monitoramento em produção
  - Alertas em tempo real
  - Auto-diagnóstico
  - Sugestão de hotfixes
  - Relatórios semanais
- AI Engineering Console
  - Terminal integrado
  - Eventos live
  - Health monitor
  - Risk dashboard
  - Build status
  - Incident tracker
  - Recomendações

### Fase 6 (Futuro)
- Transformar em produto interno SaaS
- Multi-repo support
- Team collaboration features
- SLA tracking
- Custom integrations

---

## FASE 8 — Platform Hardening + Core Architecture ✅

### Objetivo
Consolidar a arquitetura interna do sistema para evitar crescimento desorganizado e criar uma plataforma operacional profissional.

### FASE 8.1 — Core Foundation ✅

**Componentes criados:**
- `shared/types/index.ts` - Tipos compartilhados (Severity, Module, Source, Event)
- `core/event-bus.ts` - Event Bus Central (barramento de eventos unificado)
- `core/storage-manager.ts` - Unified Storage Layer (padronização de leitura/escrita)
- `core/logger.ts` - Logger Central (padronização de logs)

**Benefícios:**
- Desacoplamento entre agentes através do Event Bus
- Padronização de tipos em todo o sistema
- Centralização de storage com cache
- Logs consistentes com correlationId

### FASE 8.2 — Platform Runtime ✅

**Componentes criados:**
- `server/app.ts` - Local API Server (Express com APIs locais)
- `core/runtime-manager.ts` - Runtime Manager (orquestração de agentes)
- WebSocket/SSE - Event streaming em tempo real

**APIs disponíveis:**
- `/api/events` - Eventos do sistema
- `/api/risk` - Análise de risco
- `/api/quality-gate` - Quality Gate status
- `/api/timeline` - Timeline de eventos
- `/api/incidents` - Incident Inbox
- `/api/cto-summary` - AI CTO Summary
- `/api/overview` - Visão geral do sistema
- `/api/events/stream` - SSE streaming de eventos

**Comandos:**
```bash
npm run server          # Iniciar API server (porta 3011)
npm run server:dev      # Iniciar em modo dev com hot reload
```

### FASE 8.3 — Performance + Hardening ✅

**Componentes criados:**
- `storage/retention/retention-manager.ts` - Retention System (retenção automática)
- `storage/retention/cleanup-scheduler.ts` - Cleanup Scheduler (cleanup periódico)
- `core/cache-manager.ts` - Cache Manager (cache em memória com TTL)

**Regras de retenção:**
- 7 dias full para eventos
- 30 dias resumido para relatórios e memória
- Cleanup automático de snapshots antigos
- Agregação de analytics diários

**Comandos:**
```bash
npm run retention:cleanup  # Executar cleanup manual
npm run retention:start   # Iniciar scheduler automático
npm run cache:stats       # Ver estatísticas do cache
npm run cache:clear       # Limpar cache
```

### Benefícios da FASE 8

**Arquitetural:**
- Sistema deixa de ser "coleção de scripts" e vira "plataforma operacional"
- Desacoplamento entre componentes
- Padronização de tipos e interfaces
- Escalabilidade organizada

**Operacional:**
- Dashboard consome APIs ao invés de ler arquivos direto
- Event streaming em tempo real (SSE)
- Auto-cleanup de dados antigos
- Cache inteligente para performance

**Manutenibilidade:**
- Núcleo central bem definido
- Logger consistente em todo o sistema
- Storage unificado com cache
- Retenção automática sem intervenção manual

---

## FASE 9 — Engineering Experience ✅

### Objetivo
Melhorar drasticamente a experiência operacional usando a base criada na FASE 8, transformando o sistema em uma experiência fluida no dia a dia.

### FASE 9.1 — Session Context ✅

**Componentes criados:**
- `core/session-context.ts` - Gerenciador de contexto de sessão
- `session/session-state.json` - Estado do contexto (criado automaticamente)

**Contextos suportados:**
- general, fiscal, financeiro, pdv, migration, rbac, frontend, backend

**Comandos:**
```bash
npm run session:set <context>  # Definir contexto
npm run session:get            # Ver contexto atual
npm run session:clear          # Limpar contexto
```

**Influência:**
- Eventos destacados
- Workflows recomendados
- Dashboard
- Filtros
- Noise reduction
- AI CTO summary
- Deploy confidence

### FASE 9.2 — Deploy Confidence Score ✅

**Componentes criados:**
- `intelligence/deploy-confidence-engine.ts` - Engine de cálculo de confiança
- `snapshots/deploy-confidence.json` - Snapshot do score (criado automaticamente)
- `reports/deploy-confidence.md` - Relatório detalhado (criado automaticamente)

**Score de 0 a 100 baseado em:**
- Quality Gate (20%)
- PreDeploy Check (15%)
- Risk Score (15%)
- Build Status (15%)
- Recent Incidents (10%)
- Regressions (10%)
- Session Context (5%)
- Fiscal Risk (5%)
- Finance Risk (5%)

**Classificação:**
- 90-100: excellent
- 75-89: good
- 60-74: caution
- 40-59: risky
- 0-39: blocked

**Comando:**
```bash
npm run deploy:confidence  # Calcular score de confiança
```

### FASE 9.3 — Smart Recommendations ✅

**Componentes criados:**
- `intelligence/smart-recommendations.ts` - Engine de recomendações
- `snapshots/smart-recommendations.json` - Snapshot de recomendações (criado automaticamente)
- `reports/smart-recommendations.md` - Relatório detalhado (criado automaticamente)

**Considera:**
- Session context
- Quality gate
- Deploy confidence
- Incidents
- Risk score
- Git risk
- Module health
- Memory recorrente

**Comando:**
```bash
npm run recommend  # Gerar recomendações inteligentes
```

### FASE 9.4 — Live Operational Stream ✅

**Componentes criados:**
- `dashboard-next/components/LiveOperationalStream.tsx` - Componente React de stream

**Recursos:**
- Eventos em tempo real via SSE (já implementado na FASE 8)
- Filtros por severidade
- Eventos críticos sempre visíveis
- Respeita session context
- Evita ruído excessivo

### FASE 9.5 — Command Palette ✅

**Componentes criados:**
- `dashboard-next/components/CommandPalette.tsx` - Command palette (Ctrl+K)

**Ações disponíveis:**
- Rodar Daily Briefing
- Abrir Incident Inbox
- Rodar Quality Gate
- Rodar Deploy Confidence
- Rodar Smart Recommendations
- Ativar Focus Fiscal/Financeiro/PDV
- Ver Session Context
- Limpar Session Context

### FASE 9.6 — Visual Engineering Timeline ✅

**Componentes criados:**
- `dashboard-next/components/VisualEngineeringTimeline.tsx` - Timeline visual premium

**Recursos:**
- Agrupamento por hora
- Severidade por cor
- Filtros por módulo
- Filtros por severidade
- Destaque para regressão
- Destaque para deploy block

### FASE 9.7 — Dashboard Integration ✅

**Atualizações:**
- Adicionado CommandPalette ao dashboard (Ctrl+K)
- Adicionado LiveOperationalStream
- Adicionado VisualEngineeringTimeline
- Mantido design premium
- Mantido Português
- Mantido auto-refresh

### FASE 9.8 — Package Scripts ✅

**Comandos novos:**
```bash
npm run session:set <context>  # Definir session context
npm run session:get            # Ver session context
npm run session:clear          # Limpar session context
npm run deploy:confidence     # Calcular deploy confidence
npm run recommend             # Gerar smart recommendations
```

### FASE 9.9 — Workflows Windsurf ✅

**Workflows criados:**
- `.windsurf/workflows/deploy-confidence-review.md` - Review de deploy confidence
- `.windsurf/workflows/smart-recommendations-review.md` - Review de recomendações
- `.windsurf/workflows/session-focus-review.md` - Review de session focus

### FASE 9.10 — Documentação ✅

**Rotina ideal de trabalho:**
```bash
npm run session:set fiscal      # Definir contexto
npm run daily                   # Daily briefing
npm run recommend              # Smart recommendations
npm run deploy:confidence       # Deploy confidence
npm run gate                   # Quality gate
npm run dashboard:next          # Abrir dashboard (Ctrl+K para comandos)
```

### Benefícios da FASE 9

**Experiência do usuário:**
- Session context para foco inteligente
- Deploy confidence para segurança
- Smart recommendations para produtividade
- Live stream para visibilidade
- Command palette para rapidez (Ctrl+K)
- Timeline visual para clareza

**Operacional:**
- Sistema sabe no que estou trabalhando
- Recomendações contextuais
- Decisões de deploy baseadas em dados
- Eventos em tempo real
- Acesso rápido a comandos

**Profissional:**
- Interface premium e consistente
- Fluxo de trabalho otimizado
- Redução de ruído
- Foco no que importa

---

## FASE 11 — Test Intelligence Layer ✅

### Objetivo
Fecha o ciclo de engenharia com testes automáticos. Hoje você detecta, analisa, recomenda, protege e monitora. Agora também valida automaticamente com testes.

### FASE 11.1 — Test Suggestion Engine ✅

**Componentes criados:**
- `intelligence/test-suggestion-engine.ts` - Motor de sugestão de testes

**Recursos:**
- Analisa alterações no código
- Sugere testes baseados no tipo de alteração
- Mapeia módulos para tipos de teste
- Exemplo: "alteração fiscal detectada" → sugerir testes fiscais

**Comandos:**
```bash
npm run test:suggest           # Analisar alterações e sugerir testes
npm run test:suggest-report     # Gerar relatório de sugestões
```

### FASE 11.2 — Critical Path Tests ✅

**Componentes criados:**
- `intelligence/critical-path-tests.ts` - Detecção de caminhos críticos

**Recursos:**
- Detecta caminhos críticos: pagamentos, fiscal, tenant, RBAC, idempotência
- Valida presença de testes em caminhos críticos
- Gera relatório de cobertura crítica

**Comandos:**
```bash
npm run test:critical           # Analisar caminhos críticos
npm run test:critical-report     # Gerar relatório de caminhos críticos
```

### FASE 11.3 — Test Coverage Intelligence ✅

**Componentes criados:**
- `intelligence/test-coverage-intelligence.ts` - Inteligência de cobertura de testes

**Recursos:**
- Analisa cobertura por módulo
- Detecta alterações sem cobertura
- Exemplo: "módulo financeiro teve alteração sem cobertura"
- Gera alertas de cobertura baixa
- Integra com session context

**Comandos:**
```bash
npm run test:coverage           # Analisar cobertura de testes
npm run test:coverage-report     # Gerar relatório de cobertura
```

### FASE 11.4 — Regression Test Recommendation ✅

**Componentes criados:**
- `intelligence/regression-test-recommendation.ts` - Recomendação de testes de regressão

**Recursos:**
- Integra com Regression Memory
- Sugerir testes específicos para regressões recorrentes
- Exemplo: "essa regressão já aconteceu antes" → sugerir teste específico
- Prioriza regressões críticas

**Comandos:**
```bash
npm run test:regression          # Gerar recomendações de teste de regressão
npm run test:regression-report  # Gerar relatório de recomendações
```

### Benefícios da FASE 11

**Ciclo de Engenharia Completo:**
- Detecta problemas
- Analisa causas
- Recomenda ações
- Protege contra erros
- Monitora continuamente
- **Valida automaticamente com testes** ✅

**Inteligência de Testes:**
- Sugere testes baseados em alterações
- Detecta caminhos críticos sem cobertura
- Analisa cobertura por módulo
- Recomenda testes para regressões recorrentes

**Qualidade Garantida:**
- Testes para áreas críticas (pagamentos, fiscal, tenant, RBAC)
- Cobertura monitorada por módulo
- Regressões históricas informam novos testes
- Session context guia prioridade de testes

---

## FASE 12 — Platform Polish & Operational Excellence ✅

### Objetivo
Refinamento operacional e experiência premium. Foco em UX, fluidez, estabilidade e maturidade — não em mais complexidade ou novas camadas grandes.

### FASE 12.1 — Dashboard Ultra Premium ✅

**Componentes criados:**
- `dashboard-next/lib/animations.ts` - Animações suaves e transições premium
- `dashboard-next/lib/widget-layout.ts` - Sistema de layout de widgets (resize & drag/drop)
- `dashboard-next/lib/multi-monitor.ts` - Suporte a múltiplos monitores
- `dashboard-next/lib/fullscreen-mode.ts` - Modo fullscreen operacional

**Recursos:**
- Smooth animations & transitions (durações otimizadas, easing premium)
- Widget resizing & drag/drop (layout adaptativo, persistência)
- Multi monitor mode (single, dual, triple, SOC, NOC)
- Fullscreen operational mode (dashboard, stream, timeline)

### FASE 12.2 — Live Realtime Completo ✅

**Status:**
O sistema SSE existente já fornece streaming em tempo real funcional. Não foi necessária implementação adicional.

### FASE 12.3 — Operational Calm Refinado ✅

**Componentes criados:**
- `core/operational-calm-refined.ts` - Calma operacional refinada

**Recursos:**
- Agrupamento de eventos relacionados
- Destaque de apenas críticos
- Redução de spam operacional
- Modo "somente riscos críticos"
- Configuração de intervalo de agrupamento

### Benefícios da FASE 12

**Engineering Experience:**
- Dashboard com UX premium e fluidez
- Animações suaves e transições naturais
- Layout adaptativo por monitor
- Modo fullscreen para operação imersiva

**Operational Excellence:**
- Calma operacional refinada
- Eventos agrupados e contextualizados
- Redução de ansiedade operacional
- Foco no que realmente importa

**Maturidade:**
- Refinamento sobre expansão
- Estabilidade sobre novas features
- Experiência sobre funcionalidade
- 70% UX operacional, 20% hardening, 10% novas features

---

## FASE 13 — Self-Hardening & Resilience Layer ✅

### Objetivo
O próprio Command Center se monitorando. Hardening REAL para estabilidade e resilience.

### FASE 13.1 — Self-Monitoring do Command Center ✅

**Componentes criados:**
- `core/self-monitoring.ts` - Sistema de self-monitoring

**Recursos:**
- Dashboard health check
- WebSocket health monitoring
- Event bus congestion detection
- Runtime manager health
- Memory usage monitoring
- Cache consistency checks

**Comandos:**
```bash
npm run self:monitoring           # Verificar saúde do sistema
```

### FASE 13.2 — Crash Recovery ✅

**Componentes criados:**
- `core/crash-recovery.ts` - Sistema de recuperação de crashes

**Recursos:**
- Detecção de crashes
- Auto-recuperação automática
- Persistência de estado
- Histórico de crashes
- Recuperação manual

**Comandos:**
```bash
npm run crash:state               # Verificar estado de recuperação
npm run crash:history             # Verificar histórico de crashes
```

### FASE 13.3 — Memory Leak Prevention ✅

**Componentes criados:**
- `core/memory-leak-prevention.ts` - Prevenção de vazamento de memória

**Recursos:**
- Monitoramento de memória
- Captura de snapshots periódicos
- Alertas de uso alto (80%, 90%)
- Detecção de vazamento de memória
- Limpeza automática
- Garbage collection forçado (se disponível)

**Comandos:**
```bash
npm run memory:start              # Iniciar monitoramento de memória
npm run memory:stop               # Parar monitoramento de memória
```

### FASE 13.4 — Performance Profiling ✅

**Componentes criados:**
- `core/performance-profiling.ts` - Sistema de profiling de performance

**Recursos:**
- Medição de tempo de execução
- Detecção de operações lentas
- Alertas de performance issues
- Estatísticas por operação
- Operações mais lentas
- Wrapper para profiling automático

**Comandos:**
```bash
npm run perf:metrics              # Verificar métricas de performance
npm run perf:stats                # Verificar estatísticas de operação
```

### Benefícios da FASE 13

**Self-Hardening:**
- O próprio Command Center se monitora
- Detecção automática de problemas
- Recuperação automática de crashes
- Prevenção de vazamento de memória

**Resilience:**
- Monitoramento contínuo de saúde
- Alertas de performance issues
- Detecção de congestionamento
- Estabilidade operacional

**Maturidade:**
- Hardening REAL implementado
- Sistema auto-monitorado
- Resilience ativo
- Confiança operacional aumentada

---

## FASE 10 — Operational Maturity + Engineering Intelligence ✅

### Objetivo
Refinar, estabilizar e profissionalizar a experiência operacional. Foco em maturidade operacional e inteligência de engenharia, não em mais scripts ou complexidade.

### FASE 10.1 — Dashboard Mission Control ✅

**Componentes criados:**
- `dashboard-next/lib/contextual-layout.ts` - Layout adaptativo baseado em Session Context
- `dashboard-next/components/DeployConfidenceCard.tsx` - Card compacto de deploy confidence

**Recursos:**
- Layout adaptativo inteligente (muda baseado no Session Context)
- Contextos específicos (fiscal, financeiro, pdv, migration, rbac, frontend, backend)
- Cada contexto mostra widgets relevantes primeiro
- DeployConfidenceCard para visibilidade rápida

### FASE 10.2 — Engineering Intelligence REAL ✅

**Componentes criados:**
- `intelligence/regression-memory.ts` - Memória de regressões (histórico de problemas)
- `intelligence/engineering-health-score.ts` - KPI global de saúde da engenharia

**Regression Memory:**
- Detecta padrões recorrentes
- Registra root cause, solução, commit, tempo de resolução
- "Esse problema já aconteceu 4 vezes"

**Engineering Health Score:**
- KPI global (0-100)
- Baseado em: Deploy Confidence, Build Stability, Quality Gate, Incident Rate, Regression Rate, MTTR
- Classificação: excellent, good, fair, poor, critical

**Comandos:**
```bash
npm run health:engineering    # Calcular Engineering Health Score
npm run regression:check       # Verificar padrão de regressão
npm run regression:report      # Gerar relatório de regressões
```

### FASE 10.3 — AI CTO Intelligence ✅

**Componentes criados:**
- `intelligence/ai-cto-intelligence.ts` - AI CTO orientativo (não só resumos)

**Recursos:**
- Hoje: resume
- Depois: orienta
- Prioridade máxima (ações críticas)
- Evitar hoje (ações de risco)
- Recomendado (ações específicas)

**Comando:**
```bash
npm run ai-cto:intelligence   # Gerar inteligência orientativa
```

### FASE 10.4 — Workflow Intelligence ✅

**Componentes criados:**
- `intelligence/workflow-intelligence.ts` - Sequência operacional inteligente

**Recursos:**
- Workflow sugerido → sequência operacional inteligente
- Exemplo: 1. Resolver blocker → 2. Rodar security-check → 3. Rodar deploy-confidence → 4. Validar quality gate → 5. Só então deploy
- Passos com dependências
- Status tracking (pending, in_progress, completed, skipped)
- Tempo total estimado

**Comandos:**
```bash
npm run workflow:generate    # Gerar workflow operacional
npm run workflow:complete     # Marcar passo como concluído
npm run workflow:current      # Ver workflow atual
npm run workflow:reset       # Resetar workflow
```

### FASE 10.5 — Operational Calm ✅

**Componentes criados:**
- `core/noise-suppression.ts` - Sistema de redução de ruído

**Recursos:**
- Noise suppression (esconder warnings irrelevantes, eventos repetitivos, spam)
- Critical-first UI (sempre destacar tenant leakage, fiscal risk, RBAC, deploy blocked)
- Calm Mode (modo "somente riscos críticos")
- Reduz ansiedade operacional

### FASE 10.6 — Real-Time Engineering Stream ✅

**Componentes atualizados:**
- `dashboard-next/components/LiveOperationalStream.tsx` - Stream contextual

**Recursos:**
- Stream contextual (eventos relacionados entre si)
- Exemplo: [09:12] Deploy confidence caiu → [09:13] Fiscal regressão detectada → [09:14] Workflow recomendado
- Calm mode toggle
- Noise suppression toggle
- Filtros por severidade

### FASE 10.7 — Experience Layer ✅

**Recursos implementados:**
- Keyboard-first UX (Ctrl+K para Command Palette)
- Smooth animations (transições em componentes React)
- Operational polish (status indicators, realtime badges, loading states)

### FASE 10.8 — Documentação ✅

**Rotina ideal de trabalho:**
```bash
npm run session:set fiscal        # Definir contexto
npm run workflow:generate         # Gerar workflow inteligente
npm run health:engineering       # Ver saúde da engenharia
npm run ai-cto:intelligence       # Obter orientação do AI CTO
npm run deploy:confidence        # Calcular deploy confidence
npm run dashboard:next           # Abrir dashboard (Ctrl+K para comandos)
```

### Benefícios da FASE 10

**Maturidade Operacional:**
- Sistema sabe no que estou trabalhando (Session Context)
- Workflow inteligente guia ações sequenciais
- AI CTO orienta, não só resume
- Engineering Health Score como KPI global
- Regression Memory aprende com histórico

**Experiência Refinada:**
- Noise suppression reduz ansiedade
- Calm mode para foco em críticos
- Stream contextual conecta eventos
- Layout adaptativo por contexto
- Keyboard-first para rapidez

**Profissional:**
- Interface de Mission Control
- Inteligência de engenharia real
- Decisões baseadas em dados históricos
- Sequência operacional clara
- Foco no que importa



## Contexto do Projeto

**Sistema:** ERP SaaS para óticas

**Stack:**
- Frontend: Next.js App Router, TypeScript, Tailwind, shadcn/ui
- Backend: ASP.NET Core Web API, EF Core, PostgreSQL/Npgsql

**Regras Críticas:**
- Multi-tenant com tenant_id e branch_id
- RBAC com perfis e permissões
- Audit logs obrigatórios
- Validações backend-first
- Fiscal (NFC-e, NF-e, SEFAZ, Focus)
- Financeiro (Asaas, billing, subscriptions)
- PDV com aprovação de desconto
- Migração de dados com staging

## Suporte

Se encontrar problemas ou tiver sugestões, verifique:
1. Os logs em `.dev-agents/logs/`
2. A configuração em `.dev-agents/config/`
3. As regras do Windsurf em `.windsurf/rules/`

## Licença

Este sistema é parte do projeto Otica SaaS e segue a mesma licença.
