# PROJECT_COMPLETION_ROADMAP.md

**Created:** 2026-06-02  
**Type:** Completion Roadmap  
**Status:** IN PROGRESS  

---

## Fase 1 — Estabilização Crítica

**Objetivo:** Garantir que a base do sistema está sólida antes de continuar.

### 1.1 Auth/Login
- ✅ Login funcional
- ✅ JWT refresh token
- ✅ /auth/me
- ✅ /auth/permissions/my
- ⚠️ MFA incompleto
- ⚠️ Recuperação de senha

**Próxima ação:** Validar MFA e recuperação de senha

---

### 1.2 RBAC
- ✅ PermissionService refatorado (CQRS)
- ✅ Admin bypass funcional
- ✅ Tenant isolation
- ⚠️ Legado RBAC desativado (PermissionsController, AdminPermissionsController, etc.)

**Próxima ação:** Remover legado RBAC desativado

---

### 1.3 Tenant/Branch
- ✅ CRUD tenants funcional
- ✅ CRUD filiais funcional
- ✅ Branch scope
- ⚠️ Transferência entre filiais
- ⚠️ Hierarquia de filiais

**Próxima ação:** Implementar transferência entre filiais

---

### 1.4 Build Frontend/Backend
- ✅ Backend build verde
- ⚠️ Frontend build não validado

**Próxima ação:** Rodar `npm run build` e corrigir erros

---

### 1.5 Migrations
- ✅ Migrations aplicadas
- ⚠️ Índices podem estar faltando
- ⚠️ Unique constraints podem estar incompletas

**Próxima ação:** Validar índices e constraints no banco

---

### 1.6 Sidebar
- ✅ Sidebar funcional
- ⚠️ Alguns módulos podem não aparecer corretamente

**Próxima ação:** Validar sidebar com permissões

---

### 1.7 Contrato Frontend/Backend
- ✅ Contrato básico funcional
- ⚠️ Alguns endpoints podem não existir

**Próxima ação:** Validar contrato frontend/backend

---

## Fase 2 — Finalizar Cadastros

**Objetivo:** Completar todos os módulos de cadastro.

### 2.1 Clientes
- ✅ CRUD clientes funcional
- ✅ Grupos, Tags, Bloqueios, Limites
- ⚠️ Histórico completo
- ⚠️ Integração fiscal
- ⚠️ Validações avançadas

**Próxima ação:** Implementar histórico e validações

---

### 2.2 Convênios
- ✅ CRUD convênios funcional
- ⚠️ Integração com vendas
- ⚠️ Validações

**Próxima ação:** Implementar integração com vendas

---

### 2.3 Grupos
- ✅ CRUD grupos funcional
- ✅ Links clientes-grupos
- ⚠️ Descontos por grupo

**Próxima ação:** Implementar descontos por grupo

---

### 2.4 Tags
- ✅ CRUD tags funcional
- ✅ Links clientes-tags
- ✅ Filtros por tag

**Próxima ação:** Validar filtros

---

### 2.5 Origens
- ✅ CRUD origens funcional
- ✅ Filtros por origem

**Próxima ação:** Validar filtros

---

### 2.6 Profissões
- ✅ CRUD profissões funcional
- ✅ Filtros por profissão

**Próxima ação:** Validar filtros

---

### 2.7 Empresas Conveniadas
- ✅ Backend funcional
- ❌ Frontend não existe

**Próxima ação:** Criar frontend

---

### 2.8 Dependentes
- ❌ Não iniciado

**Próxima ação:** Implementar dependentes

---

### 2.9 Limites
- ✅ CRUD limites funcional
- ⚠️ Validação em vendas

**Próxima ação:** Implementar validação em vendas

---

### 2.10 Bloqueios
- ✅ CRUD bloqueios funcional
- ⚠️ Validação em vendas

**Próxima ação:** Implementar validação em vendas

---

### 2.11 LGPD
- ✅ CRUD consents funcional
- ⚠️ Validação completa
- ⚠️ Exclusão de dados

**Próxima ação:** Implementar validação e exclusão

---

### 2.12 Aniversariantes
- ❌ Não iniciado

**Próxima ação:** Implementar aniversariantes

---

### 2.13 Condições de Pagamento
- ❌ Não iniciado

**Próxima ação:** Implementar condições de pagamento

---

## Fase 3 — Finalizar Comercial/PDV

**Objetivo:** Completar PDV e integração com estoque e fiscal.

### 3.1 Produtos
- ✅ CRUD produtos funcional
- ✅ Categorias
- ⚠️ Preços por filial
- ⚠️ Estoque atual
- ⚠️ Filtros avançados

**Próxima ação:** Implementar preços por filial e estoque atual

---

### 3.2 Estoque
- ✅ CRUD estoque funcional
- ✅ Movimentações
- ✅ Ajustes
- ⚠️ Baixa automática em vendas
- ⚠️ Validação de estoque mínimo
- ⚠️ Transferência entre filiais

**Próxima ação:** Implementar baixa automática em vendas

---

### 3.3 Caixa
- ✅ CRUD caixa funcional
- ✅ Sangria/Suprimento
- ⚠️ Validação de caixa aberto em vendas
- ⚠️ Fechamento de caixa
- ⚠️ Relatório de caixa

**Próxima ação:** Implementar validação de caixa aberto em vendas

---

### 3.4 Vendas
- ✅ CRUD vendas funcional
- ✅ Itens de venda
- ✅ Pagamentos
- ⚠️ Validação de caixa aberto
- ⚠️ Baixa de estoque
- ⚠️ Validação de pagamento = total
- ⚠️ Idempotência
- ⚠️ Cancelamento com estorno
- ⚠️ Comissão
- ⚠️ Integração fiscal

**Próxima ação:** Implementar validação de caixa aberto

---

### 3.5 Descontos
- ✅ Tabelas de desconto
- ⚠️ Regras de desconto
- ⚠️ Aprovação gerente
- ⚠️ Integração com vendas

**Próxima ação:** Implementar aprovação gerente

---

### 3.6 Cancelamento
- ⚠️ Cancelamento de venda
- ⚠️ Estorno de estoque
- ⚠️ Estorno de pagamento
- ⚠️ Cancelamento fiscal

**Próxima ação:** Implementar cancelamento com estorno

---

### 3.7 Integração Fiscal
- ⚠️ Integração PDV com NFC-e
- ⚠️ Preflight fiscal
- ⚠️ Envio automático
- ⚠️ Retry em caso de erro

**Próxima ação:** Implementar integração fiscal

---

## Fase 4 — Finalizar Fiscal

**Objetivo:** Completar módulo fiscal NFC-e/NF-e.

### 4.1 NFC-e
- ✅ Backend parcial
- ✅ Worker fiscal
- ✅ Certificado
- ✅ CSC
- ⚠️ Preflight completo
- ⚠️ Envio automático
- ⚠️ Retry robusto
- ⚠️ Cancelamento
- ⚠️ Consulta status
- ⚠️ Downloads XML/DANFE

**Próxima ação:** Implementar preflight completo

---

### 4.2 NF-e
- ✅ Backend parcial
- ⚠️ Preflight completo
- ⚠️ Envio automático
- ⚠️ Retry robusto
- ⚠️ Cancelamento
- ⚠️ Consulta status
- ⚠️ Downloads XML/DANFE

**Próxima ação:** Implementar preflight completo

---

### 4.3 Séries Fiscais
- ✅ CRUD séries funcional
- ⚠️ Validação de série em uso
- ⚠️ Renumeração

**Próxima ação:** Implementar validação de série em uso

---

### 4.4 Certificado
- ✅ CRUD certificado funcional
- ⚠️ Validação de certificado
- ⚠️ Expiração

**Próxima ação:** Implementar validação de certificado

---

### 4.5 CSC
- ✅ CRUD CSC funcional
- ⚠️ Validação de CSC

**Próxima ação:** Implementar validação de CSC

---

### 4.6 Worker Fiscal
- ✅ Worker parcial
- ⚠️ Retry robusto
- ⚠️ Cancelamento
- ⚠️ Consulta status
- ⚠️ Logs detalhados

**Próxima ação:** Implementar retry robusto

---

## Fase 5 — Finalizar Financeiro

**Objetivo:** Completar módulo financeiro.

### 5.1 Contas a Receber
- ✅ Backend funcional
- ✅ Frontend funcional (Tabela com filtros, criação manual e baixa rápida)
- ✅ Integração com vendas (Geração automática em dinheiro/PIX/débito/crédito)
- ✅ Integração com cancelamento de vendas (Estorno/Cancelamento de títulos)

**Próxima ação:** Monitorar em ambiente de produção

---

### 5.2 Contas a Pagar
- ✅ Backend funcional
- ✅ Frontend funcional (Gestão de despesas de fornecedores e baixa manual)

**Próxima ação:** Monitorar em ambiente de produção

---

### 5.3 Mensalidades SaaS
- ✅ Backend funcional
- ✅ Frontend parcial
- ⚠️ Integração Asaas
- ⚠️ Webhooks

**Próxima ação:** Validar integração Asaas

---

### 5.4 Assinaturas/Billing
- ✅ Backend funcional
- ✅ Frontend parcial
- ⚠️ Plano de upgrade
- ⚠️ Downgrade

**Próxima ação:** Implementar plano de upgrade

---

### 5.5 Integração PDV/Caixa
- ✅ Geração de contas a receber automática na finalização de vendas
- ✅ Baixa automática ou estorno de contas a receber no cancelamento de vendas

**Próxima ação:** Validar em lote

---

### 5.6 Relatórios Financeiros
- ⚠️ Relatório de vendas
- ⚠️ Relatório de caixa
- ⚠️ Relatório de receitas
- ⚠️ Relatório de despesas

**Próxima ação:** Implementar relatório de vendas em Sprint dedicado (Fase 4 - Relatórios Operacionais)

---

## Fase 6 — Finalizar CRM

**Objetivo:** Completar módulo CRM.

### 6.1 Inbox
- ✅ Backend parcial
- ⚠️ Frontend incompleto
- ⚠️ Integração WhatsApp
- ⚠️ Filtros avançados

**Próxima ação:** Completar frontend

---

### 6.2 Campanhas
- ✅ Backend parcial
- ⚠️ Frontend incompleto
- ⚠️ Execução de campanha
- ⚠️ Métricas

**Próxima ação:** Completar frontend

---

### 6.3 Playbooks
- ✅ Backend parcial
- ⚠️ Frontend incompleto
- ⚠️ Execução de playbook
- ⚠️ Métricas

**Próxima ação:** Completar frontend

---

### 6.4 NBA/Scoring
- ✅ Backend parcial
- ⚠️ Frontend incompleto
- ⚠️ Algoritmo de scoring
- ⚠️ Recomendações

**Próxima ação:** Completar algoritmo de scoring

---

### 6.5 WhatsApp
- ❌ Não iniciado
- ⚠️ Integração WhatsApp API
- ⚠️ Envio de mensagens
- ⚠️ Recebimento de mensagens

**Próxima ação:** Implementar integração WhatsApp

---

### 6.6 ROI
- ⚠️ Métricas de ROI
- ⚠️ Relatórios de campanhas

**Próxima ação:** Implementar métricas de ROI

---

## Fase 7 — Relatórios

**Objetivo:** Completar módulo de relatórios.

### 7.1 Vendas
- ⚠️ Relatório de vendas por período
- ⚠️ Relatório de vendas por filial
- ⚠️ Relatório de vendas por vendedor
- ⚠️ Relatório de produtos mais vendidos

**Próxima ação:** Implementar relatório de vendas por período

---

### 7.2 Estoque
- ⚠️ Relatório de estoque atual
- ⚠️ Relatório de movimentações
- ⚠️ Relatório de produtos abaixo do mínimo

**Próxima ação:** Implementar relatório de estoque atual

---

### 7.3 Financeiro
- ⚠️ Relatório de receitas
- ⚠️ Relatório de despesas
- ⚠️ Relatório de fluxo de caixa

**Próxima ação:** Implementar relatório de receitas

---

### 7.4 Fiscal
- ⚠️ Relatório de notas emitidas
- ⚠️ Relatório de notas canceladas
- ⚠️ Relatório de status fiscal

**Próxima ação:** Implementar relatório de notas emitidas

---

### 7.5 Clientes
- ⚠️ Relatório de clientes ativos
- ⚠️ Relatório de novos clientes
- ⚠️ Relatório de clientes inativos

**Próxima ação:** Implementar relatório de clientes ativos

---

### 7.6 CRM
- ⚠️ Relatório de campanhas
- ⚠️ Relatório de playbooks
- ⚠️ Relatório de ROI

**Próxima ação:** Implementar relatório de campanhas

---

### 7.7 Performance
- ⚠️ Relatório de performance de vendas
- ⚠️ Relatório de performance de vendedores

**Próxima ação:** Implementar relatório de performance de vendas

---

## Fase 8 — Agentes de IA

**Objetivo:** Completar módulo de agentes de IA.

### 8.1 Painel Real
- ✅ Frontend parcial
- ⚠️ Leitura real do projeto
- ⚠️ Percentual real por módulo
- ⚠️ Health check real

**Próxima ação:** Implementar leitura real do projeto

---

### 8.2 Health Check
- ⚠️ Health check por módulo
- ⚠️ Status do banco
- ⚠️ Status do backend
- ⚠️ Status do frontend

**Próxima ação:** Implementar health check por módulo

---

### 8.3 Bugs
- ⚠️ Detecção de bugs
- ⚠️ Alertas de bugs
- ⚠️ Histórico de bugs

**Próxima ação:** Implementar detecção de bugs

---

### 8.4 Alertas
- ⚠️ Alertas de risco
- ⚠️ Alertas de regressão
- ⚠️ Notificações

**Próxima ação:** Implementar alertas de risco

---

### 8.5 Regressões
- ⚠️ Detecção de regressão
- ⚠️ Comparação de snapshots
- ⚠️ Histórico de regressões

**Próxima ação:** Implementar detecção de regressão

---

### 8.6 Roadmap Automático
- ⚠️ Geração automática de roadmap
- ⚠️ Priorização automática
- ⚠️ Estimativa de tempo

**Próxima ação:** Implementar geração automática de roadmap

---

## Fase 9 — QA Final

**Objetivo:** Validação completa do sistema.

### 9.1 Testes Runtime
- ⚠️ Testes de integração
- ⚠️ Testes E2E
- ⚠️ Testes de performance

**Próxima ação:** Implementar testes de integração

---

### 9.2 Testes Multi-Tenant
- ⚠️ Isolamento de tenants
- ⚠️ Performance multi-tenant
- ⚠️ Segurança multi-tenant

**Próxima ação:** Implementar testes de isolamento de tenants

---

### 9.3 Testes Filial
- ⚠️ Branch scope
- ⚠️ Transferência entre filiais
- ⚠️ Estoque por filial

**Próxima ação:** Implementar testes de branch scope

---

### 9.4 Testes Fiscal
- ⚠️ Preflight fiscal
- ⚠️ Envio NFC-e/NF-e
- ⚠️ Cancelamento fiscal
- ⚠️ Downloads XML/DANFE

**Próxima ação:** Implementar testes de preflight fiscal

---

### 9.5 Testes PDV
- ⚠️ Fluxo completo de venda
- ⚠️ Validação de caixa
- ⚠️ Baixa de estoque
- ⚠️ Integração fiscal

**Próxima ação:** Implementar testes de fluxo completo de venda

---

### 9.6 Testes Permissões
- ⚠️ RBAC funcional
- ⚠️ Admin bypass
- ⚠️ Overrides

**Próxima ação:** Implementar testes de RBAC funcional

---

### 9.7 Testes Mobile/PWA
- ⚠️ Responsividade
- ⚠️ Performance mobile
- ⚠️ PWA funcional

**Próxima ação:** Implementar testes de responsividade

---

### 9.8 Deploy Confidence
- ⚠️ CI/CD
- ⚠️ Deploy automático
- ⚠️ Rollback automático

**Próxima ação:** Implementar CI/CD

---

## Ordem Recomendada

**Prioridade Alta:**
1. Fase 1 — Estabilização Crítica
2. Fase 3 — Finalizar Comercial/PDV
3. Fase 4 — Finalizar Fiscal

**Prioridade Média:**
4. Fase 2 — Finalizar Cadastros
5. Fase 5 — Finalizar Financeiro
6. Fase 6 — Finalizar CRM

**Prioridade Baixa:**
7. Fase 7 — Relatórios
8. Fase 8 — Agentes de IA
9. Fase 9 — QA Final
