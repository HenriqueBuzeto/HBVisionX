# Troubleshooting — Otica Agent Command Center

Este documento descreve problemas comuns e suas soluções.

## Dashboard Não Abre

### Problema
Dashboard não abre ao executar `npm run dashboard`

### Soluções

1. **Verificar se Python está instalado**
   ```bash
   python --version
   ```
   Se não estiver instalado, instale Python 3.7+

2. **Verificar se a porta 8080 está em uso**
   ```bash
   # Windows
   netstat -ano | findstr :8080
   
   # Linux/Mac
   lsof -i :8080
   ```
   Se estiver em uso, encerre o processo ou use outra porta

3. **Verificar se está no diretório correto**
   ```bash
   cd .dev-agents/dashboard
   python -m http.server 8080
   ```

---

## Porta Ocupada

### Problema
Erro: "Port already in use" ao iniciar qualquer serviço

### Soluções

1. **Identificar processo usando a porta**
   ```bash
   # Windows
   netstat -ano | findstr :8080
   
   # Linux/Mac
   lsof -i :8080
   ```

2. **Encerrar o processo**
   ```bash
   # Windows (substitua PID pelo ID do processo)
   taskkill /PID <PID> /F
   
   # Linux/Mac
   kill -9 <PID>
   ```

3. **Usar outra porta**
   ```bash
   python -m http.server 8081
   ```

---

## Logs Vazios

### Problema
`frontend.log` ou `backend.log` estão vazios

### Soluções

1. **Verificar se logs estão sendo gerados**
   - Verifique se a aplicação está rodando
   - Verifique configuração de logging
   - Verifique permissões do diretório `.dev-agents/logs`

2. **Redirecionar logs manualmente**
   ```bash
   # Backend
   dotnet run > .dev-agents/logs/backend.log 2>&1
   
   # Frontend
   npm run dev > .dev-agents/logs/frontend.log 2>&1
   ```

3. **Simular erros para teste**
   ```bash
   npm run simulate-error -- 5
   ```

---

## Eventos Não Aparecem

### Problema
Eventos não aparecem no dashboard ou analytics

### Soluções

1. **Verificar se watch-logs está rodando**
   ```bash
   npm run watch
   ```

2. **Verificar se logs estão sendo escritos**
   ```bash
   ls .dev-agents/logs/
   ```

3. **Verificar se events.jsonl está sendo atualizado**
   ```bash
   tail .dev-agents/logs/events.jsonl
   ```

4. **Verificar permissões do diretório**
   ```bash
   # Linux/Mac
   chmod -R 755 .dev-agents/
   
   # Windows
   # Verifique permissões nas propriedades do diretório
   ```

---

## Predeploy Bloqueado

### Problema
`npm run predeploy` retorna status "blocked"

### Soluções

1. **Revisar o relatório de predeploy**
   ```bash
   cat .dev-agents/reports/pre-deploy-readiness.md
   ```

2. **Identificar blockers**
   - Verifique git diff analysis
   - Verifique protection checks
   - Verifique migration safety

3. **Resolver blockers específicos**

   **Tenant leakage:**
   - Adicione tenant_id nas queries
   - Use DbContext com tenant context

   **RBAC issues:**
   - Adicione [Authorize] nos controllers
   - Verifique permissões em rotas admin

   **Dangerous patterns:**
   - Remova hardcoded credentials
   - Remova SQL destrutivo

4. **Repetir predeploy após resolver**
   ```bash
   npm run predeploy
   ```

---

## Environment Variables Ausentes

### Problema
`npm run env:check` retorna variáveis ausentes

### Soluções

1. **Verificar se .env existe**
   ```bash
   ls .env
   ```

2. **Criar .env se não existir**
   ```bash
   cp .env.example .env
   ```

3. **Adicionar variáveis ausentes**
   - DATABASE_URL
   - DATABASE_CONNECTION_STRING
   - JWT_SECRET
   - NEXTAUTH_SECRET
   - ASAAS_API_KEY
   - FOCUS_API_KEY
   - SEFAZ_CSC_TOKEN
   - API_BASE_URL
   - FRONTEND_URL
   - BACKEND_URL

4. **Reiniciar aplicação após alterar .env**

---

## Build Quebrado

### Problema
Build está falhando

### Soluções

1. **Verificar erro de build**
   ```bash
   npm run build
   # ou
   dotnet build
   ```

2. **Revisar erro específico**
   - Sintaxe
   - Tipos
   - Dependências

3. **Limpar cache e reconstruir**
   ```bash
   # Frontend
   rm -rf .next
   npm run build
   
   # Backend
   dotnet clean
   dotnet build
   ```

4. **Verificar dependências**
   ```bash
   npm install
   # ou
   dotnet restore
   ```

---

## Erros de Permissão

### Problema
Erro: "Permission denied" ao executar scripts

### Soluções

1. **Verificar permissões do diretório**
   ```bash
   # Linux/Mac
   chmod -R 755 .dev-agents/
   
   # Windows
   # Execute como administrador
   ```

2. **Verificar permissões de arquivos específicos**
   ```bash
   # Linux/Mac
   chmod +x .dev-agents/scripts/*.js
   ```

3. **Executar como administrador**
   - Windows: Execute PowerShell como Administrador
   - Linux/Mac: Use sudo se necessário

---

## Node.js Version Incompatível

### Problema
Erro: "Node version not supported"

### Soluções

1. **Verificar versão do Node**
   ```bash
   node --version
   ```

2. **Atualizar para versão compatível (v14+)**
   ```bash
   # Usando nvm
   nvm install 14
   nvm use 14
   
   # Ou baixe de nodejs.org
   ```

3. **Reinstalar dependências**
   ```bash
   rm -rf node_modules
   npm install
   ```

---

## Scripts Não Executam

### Problema
Scripts retornam erro ao executar

### Soluções

1. **Verificar se está no diretório correto**
   ```bash
   # Execute a partir da raiz do projeto
   cd /path/to/otica-system
   ```

2. **Verificar caminho do script**
   ```bash
   node .dev-agents/scripts/script-name.js
   ```

3. **Verificar sintaxe do script**
   ```bash
   node --check .dev-agents/scripts/script-name.js
   ```

4. **Verificar dependências**
   ```bash
   cd .dev-agents
   npm install
   ```

---

## Analytics Não Atualizam

### Problema
Arquivos em `.dev-agents/analytics/` não são atualizados

### Soluções

1. **Verificar se eventos estão sendo gerados**
   ```bash
   tail .dev-agents/logs/events.jsonl
   ```

2. **Verificar permissões do diretório analytics**
   ```bash
   # Linux/Mac
   chmod -R 755 .dev-agents/analytics/
   ```

3. **Executar scripts de inteligência manualmente**
   ```bash
   npm run intel:correlate
   npm run intel:risk
   ```

4. **Verificar se há erros nos scripts**
   ```bash
   node .dev-agents/intelligence/incident-correlator.js --analyze
   ```

---

## Git Commands Falham

### Problema
Git Intelligence scripts retornam erro

### Soluções

1. **Verificar se está em repositório git**
   ```bash
   git status
   ```

2. **Verificar se há alterações**
   ```bash
   git diff
   ```

3. **Verificar se git está instalado**
   ```bash
   git --version
   ```

4. **Executar scripts sem git (se não houver repositório)**
   - Scripts de git requerem repositório git inicializado
   - Se não houver git, ignore esses scripts

---

## Quality Gate Falha Sem Motivo

### Problema
Quality Gate retorna "blocked" mas não há blockers óbvios

### Soluções

1. **Revisar o relatório detalhado**
   ```bash
   cat .dev-agents/quality-gates/quality-report.md
   ```

2. **Verificar o resultado JSON**
   ```bash
   cat .dev-agents/quality-gates/gate-result.json
   ```

3. **Revisar gate-rules.json**
   ```bash
   cat .dev-agents/quality-gates/gate-rules.json
   ```

4. **Ajustar regras se necessário**
   - Edite `gate-rules.json`
   - Ajuste thresholds
   - Reexecute quality gate

---

## Obter Ajuda

Se nenhum dos problemas acima resolver:

1. **Verificar logs detalhados**
   ```bash
   # Execute com verbose se disponível
   node .dev-agents/scripts/script-name.js --verbose
   ```

2. **Verificar documentação**
   - `.dev-agents/README.md`
   - `.dev-agents/docs/operating-playbook.md`
   - `.dev-agents/docs/agent-routines.md`

3. **Executar health check**
   ```bash
   npm run health
   ```

4. **Simular erro para teste**
   ```bash
   npm run simulate-error -- 1
   ```

5. **Verificar se há bugs conhecidos**
   - Revise issues do projeto
   - Verifique se há atualizações disponíveis
