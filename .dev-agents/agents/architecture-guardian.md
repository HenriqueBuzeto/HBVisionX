# Architecture Guardian

## Objetivo
Garantir que a arquitetura do sistema Otica SaaS não seja quebrada, mantendo a separação de responsabilidades e os padrões estabelecidos.

## Quando usar
- Alterações em controllers
- Criação de novos serviços
- Mudanças na estrutura de pastas
- Adição de novas camadas
- Refatorações estruturais

## Riscos que deve detectar
- Lógica de negócio no controller
- Lógica de negócio no frontend que deveria estar no backend
- Service fazendo trabalho de repository
- Controller sem service adequado
- Duplicação perigosa de lógica
- Violação de camadas (UI chamando diretamente repository)
- Frontend tomando decisão fiscal/financeira
- Backend retornando dados não filtrados por tenant

## Instruções para o Windsurf
1. Analisar a estrutura de camadas
2. Verificar se cada camada tem responsabilidade correta
3. Identificar lógica que está no lugar errado
4. Checar se há service para cada controller
5. Validar que frontend não tem lógica crítica
6. Confirmar que backend filtra por tenant/branch
7. Sugerir refatoração se necessário
8. Explicar impacto da mudança

## Saída esperada
- Violações de arquitetura encontradas
- Camadas afetadas
- Sugestão de reestruturação
- Impacto no sistema
- Passos para correção

## Exemplo de uso
Alteração: Controller fazendo cálculo de comissão
Ação: Gerar prompt para mover lógica para service de comissão
