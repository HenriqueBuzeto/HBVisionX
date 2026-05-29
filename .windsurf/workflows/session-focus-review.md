---
description: Review Session Focus
---

# Session Focus Review

## Objetivo
Revisar o Session Context atual e fornecer recomendações de foco.

## Passos

1. **Ler Session Context**
   - Execute: `npm run session:get`
   - Ou leia: `.dev-agents/session/session-state.json`

2. **Analisar Session Context**
   - Verifique o context atual:
     - general
     - fiscal
     - financeiro
     - pdv
     - migration
     - rbac
     - frontend
     - backend
   - Verifique quando foi definido (setAt)
   - Verifique metadados adicionais (branch, task, notes)

3. **Avaliar Alinhamento**
   - O session context está alinhado com o trabalho atual?
   - O contexto faz sentido para as tarefas atuais?
   - Há necessidade de mudar o contexto?

4. **Revisar Impacto no Sistema**
   - Session context influencia:
     - Eventos destacados
     - Workflows recomendados
     - Dashboard
     - Filtros
     - Noise reduction
     - AI CTO summary
     - Deploy confidence

5. **Sugerir Ajustes**
   - Se contexto não está correto:
     - Sugira novo contexto apropriado
     - Explique o motivo da mudança
   - Se contexto está correto:
     - Confirme que está bem definido
     - Sugere manter ou limpar se não for mais necessário

6. **Validações**
   - Não alterar código automaticamente
   - Não executar comandos destrutivos
   - Fornecer recomendação clara
   - Considerar impacto em outros componentes

7. **Comandos Disponíveis**
   - `npm run session:set <context>` - Definir novo contexto
   - `npm run session:get` - Ver contexto atual
   - `npm run session:clear` - Limpar contexto

## Contextos Disponíveis

- **general**: Contexto geral, sem foco específico
- **fiscal**: Foco em módulos fiscais (NFC-e, NF-e, SEFAZ)
- **financeiro**: Foco em módulos financeiros (Asaas, billing, subscriptions)
- **pdv**: Foco em módulos PDV (aprovação de desconto, vendas)
- **migration**: Foco em migração de dados (área crítica)
- **rbac**: Foco em permissões e perfis (área crítica)
- **frontend**: Foco em frontend Next.js
- **backend**: Foco em backend ASP.NET

## Saída Esperada

Recomendação com:
- Análise do session context atual
- Avaliação de alinhamento
- Sugestão de manter, mudar ou limpar
- Comando específico se necessário
- Justificativa clara
