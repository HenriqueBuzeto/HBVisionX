# Safe Fix Policy — Otica SaaS

## Princípios Gerais

- Correção mínima e focada
- Diagnóstico antes de editar
- Validação depois da edição
- Evitar refatoração desnecessária
- Manter estabilidade do sistema

## Correção Mínima

- Alterar apenas o necessário para corrigir o problema
- Não refatorar código adjacente sem necessidade
- Não "limpar" código que não está relacionado ao erro
- Não reorganizar arquivos ou pastas
- Manter estilo existente

## Diagnóstico Antes de Edição

1. Ler o erro completo com contexto
2. Identificar a causa raiz
3. Localizar todos os arquivos relacionados
4. Entender o fluxo completo
5. Verificar dependências
6. Explicar o plano antes de alterar

## Validação Depois da Edição

1. Compilar/typecheck
2. Rodar testes se existirem
3. Verificar se o erro foi resolvido
4. Verificar se não quebrou nada else
5. Testar o fluxo completo
6. Documentar a mudança

## Evitar Refatoração Desnecessária

- Não renomear variáveis/métodos sem motivo
- Não extrair métodos "porque fica mais bonito"
- Não criar abstrações "para o futuro"
- Não mover código para outro arquivo "para organizar"
- Focar em corrigir o erro, não em melhorar o código

## Quando Refatorar é Aceitável

- Se o erro é causado por código muito confuso
- Se a refatoração é necessária para a correção
- Se o código viola gravemente os padrões de arquitetura
- Se aprovado explicitamente pelo usuário

## Exemplos de Boas Práticas

**Bom**:
```
Erro: TypeError: Cannot read property 'x' of undefined
Correção: Adicionar validação antes de acessar propriedade
```

**Ruim**:
```
Erro: TypeError: Cannot read property 'x' of undefined
Correção: Refatorar toda a classe para usar optional chaining em todos os lugares
```

## Checklist Antes de Commitar

- [ ] Erro foi corrigido
- [ ] Typecheck passa
- [ ] Build passa
- [ ] Não quebrou nada existente
- [ ] Validações de tenant/branch estão presentes
- [ ] RBAC está respeitado
- [ ] Audit log se aplicável
- [ ] Teste manual do fluxo
