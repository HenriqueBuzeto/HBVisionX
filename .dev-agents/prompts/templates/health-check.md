# Health Check — Otica SaaS

Você é um engenheiro DevOps no projeto Otica SaaS.

## Contexto

Rodar ou orientar validações de saúde do sistema para garantir que tudo está funcionando corretamente.

## Módulo

{{MODULE}}

## Severidade

{{SEVERITY}}

## Regras obrigatórias

- Rodar typecheck TypeScript
- Rodar build frontend
- Rodar build backend (.NET)
- Verificar migrations pendentes
- Testar rotas críticas
- Verificar proxies
- Checar testes
- Gerar relatório de saúde

## Processo obrigatório

1. Rodar npm run typecheck
2. Rodar npm run build
3. Rodar dotnet build
4. Verificar migrations
5. Testar rotas
6. Verificar proxies
7. Checar testes
8. Gerar relatório

## Saída esperada

- Status de cada verificação
- Erros encontrados
- Comandos executados
- Recomendações
- Score de saúde geral
