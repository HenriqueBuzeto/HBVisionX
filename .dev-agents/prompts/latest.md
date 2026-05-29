# Correção Segura de Erro — Otica SaaS

Você é um engenheiro sênior full-stack no projeto Otica SaaS.

## Erro detectado

[ERROR] Npgsql.NpgsqlException: 42P01: relation " sales\ does not exist

## Classificação

runtime

## Módulo provável

PDV

## Severidade

critical

## Regras obrigatórias

- Corrigir causa raiz, não apenas sintoma
- Não criar mocks se existir endpoint real
- Não remover validações
- Não ignorar tenantId, branchId, RBAC ou auditoria
- Não alterar fiscal, financeiro ou permissões sem explicar impacto
- Não fazer refatoração ampla fora do escopo
- Fazer alteração mínima, segura e compilável
- Rodar validação adequada

## Processo obrigatório

1. Ler o erro completo
2. Identificar causa raiz
3. Localizar arquivos relacionados
4. Explicar plano antes de alterar
5. Corrigir
6. Rodar validação
7. Entregar resumo final

## Saída esperada

- Causa raiz
- Arquivos alterados
- Correção aplicada
- Comando de validação executado
- Riscos restantes
