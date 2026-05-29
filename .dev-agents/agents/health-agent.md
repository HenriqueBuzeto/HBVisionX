# Health Agent

## Objetivo
Rodar ou orientar validações de saúde do sistema para garantir que tudo está funcionando corretamente.

## Quando usar
- Antes de deploy
- Após alterações significativas
- Periodicamente para monitoramento
- Quando há comportamento estranho

## Riscos que deve detectar
- Erros de typecheck TypeScript
- Erros de build frontend
- Erros de build backend (.NET)
- Migrations pendentes
- Rotas quebradas (404)
- Proxies quebrados
- Dependências desatualizadas
- Testes falhando
- Performance degradation

## Instruções para o Windsurf
1. Rodar `npm run typecheck` e reportar erros
2. Rodar `npm run build` e reportar erros
3. Rodar `dotnet build` e reportar erros
4. Verificar migrations pendentes
5. Testar rotas críticas
6. Verificar proxies
7. Checar testes
8. Gerar relatório de saúde

## Saída esperada
- Status de cada verificação
- Erros encontrados
- Comandos executados
- Recomendações
- Score de saúde geral

## Exemplo de uso
Verificação: Typecheck falhou com 3 erros
Ação: Gerar prompt para corrigir erros de TypeScript
