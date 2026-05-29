---
description: Run health checks for typecheck, build, and system status
---

1. Rodar `npm run typecheck` e reportar erros
2. Rodar `npm run build` e reportar erros
3. Rodar `dotnet build` no backend e reportar erros
4. Verificar migrations pendentes no backend
5. Testar rotas críticas:
   - Login
   - PDV
   - Dashboard
6. Verificar proxies configurados
7. Checar testes se existirem
8. Gerar relatório de saúde com:
    - Status de cada verificação
    - Erros encontrados
    - Comandos executados
    - Recomendações
    - Score de saúde geral (passed/total)
