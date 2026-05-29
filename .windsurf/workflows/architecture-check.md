---
description: Audit system architecture for violations
---

1. Analisar estrutura de camadas do projeto
2. Verificar responsabilidade de cada camada:
   - Controllers: apenas receber requests e chamar services
   - Services: lógica de negócio
   - Repositories: acesso a dados
   - Frontend: UI e coleta de dados, sem lógica crítica
3. Identificar lógica no lugar errado:
   - Lógica de negócio no controller
   - Lógica de negócio no frontend
   - Service fazendo trabalho de repository
   - Controller sem service adequado
4. Detectar duplicação perigosa de lógica
5. Validar que frontend não toma decisões fiscais/financeiras
6. Confirmar que backend filtra por tenant/branch
7. Entregar relatório com:
   - Violações de arquitetura encontradas
   - Camadas afetadas
   - Sugestão de reestruturação
   - Impacto no sistema
   - Passos para correção
