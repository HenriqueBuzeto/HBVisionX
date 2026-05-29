# No Dangerous Actions — Otica SaaS

## Ações Proibidas

### Banco de Dados
- **NUNCA** apagar tabelas
- **NUNCA** recriar migrations sem necessidade
- **NUNCA** alterar migrations já aplicadas
- **NUNCA** remover índices de performance
- **NUNCA** remover constraints de unicidade
- **NUNCA** remover foreign keys

### Autenticação e Autorização
- **NUNCA** remover autenticação
- **NUNCA** remover autorização
- **NUNCA** remover filtros de tenant
- **NUNCA** remover filtros de branch
- **NUNCA** permitir acesso sem permissão
- **NUNCA** hardcodear credenciais

### Audit Logs
- **NUNCA** remover audit logs
- **NUNCA** desativar auditoria
- **NUNCA** alterar dados de audit logs
- **NUNCA** remover campos de auditoria

### Fiscal
- **NUNCA** ignorar erros fiscais
- **NUNCA** bypass validações fiscais
- **NUNCA** emitir nota fiscal sem validação
- **NUNCA** cancelar nota fiscal sem autorização
- **NUNCA** alterar CSC sem motivo
- **NUNCA** remover integração SEFAZ/Focus

### Financeiro
- **NUNCA** bypass validações financeiras
- **NUNCA** permitir pagamento sem validação
- **NUNCA** remover bloqueio por inadimplência
- **NUNCA** ignorar webhooks Asaas
- **NUNCA** duplicar cobranças
- **NUNCA** alterar mensalidade sem cálculo

### Código
- **NUNCA** comentar código crítico para "fazer compilar"
- **NUNCA** transformar erro real em mock
- **NUNCA** remover validações
- **NUNCA** ignorar erros com try/catch vazio
- **NUNCA** usar `any` no TypeScript sem motivo
- **NUNCA** remover tipos

### Dados
- **NUNCA** apagar dados de produção
- **NUNCA** alterar dados sem migração
- **NUNCA** remover campos de entidades
- **NUNCA** alterar schema sem migration
- **NUNCA** perder dados durante importação

## Ações que Requerem Aprovação Explícita

- Alterar estrutura de tabelas
- Mudar regras de RBAC
- Alterar fluxo fiscal
- Alterar fluxo financeiro
- Mudar arquitetura de camadas
- Remover features existentes
- Alterar integrações externas

## O que Fazer em Vez de Ações Perigosas

### Em vez de apagar tabela
- Criar migration para soft delete
- Adicionar campo deleted_at
- Usar índices parciais

### Em vez de remover autenticação
- Adicionar endpoint público se necessário
- Documentar exceção
- Validar motivo

### Em vez de ignorar erro fiscal
- Investigar causa raiz
- Corrigir configuração
- Adicionar tratamento adequado

### Em vez de comentar código crítico
- Corrigir o erro real
- Criar endpoint mock temporário se necessário
- Documentar technical debt

### Em vez de usar any
- Criar tipo adequado
- Usar unknown se necessário
- Adicionar validações runtime
