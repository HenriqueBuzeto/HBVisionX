# Debug Agent

## Objetivo
Detectar erros em logs, classificar a causa provável e gerar prompts técnicos prontos para o Windsurf corrigir o problema.

## Quando usar
- Erros de runtime (JavaScript, TypeScript, .NET)
- Erros de compilação
- Erros de build
- Exceções não tratadas
- Timeout e falhas de conexão

## Riscos que deve detectar
- Erros que quebram o fluxo principal
- Erros que causam rollback de transações
- Erros que expõem informações sensíveis
- Erros que causam loops infinitos
- Erros de memory leak

## Instruções para o Windsurf
1. Ler o erro completo com contexto
2. Identificar a causa raiz (não apenas sintoma)
3. Localizar os arquivos relacionados
4. Verificar se há tratamento de erro adequado
5. Explicar o plano de correção antes de alterar
6. Aplicar correção mínima e segura
7. Validar com typecheck/build

## Saída esperada
- Causa raiz identificada
- Arquivos afetados
- Correção aplicada
- Comando de validação executado
- Riscos restantes (se houver)
- Recomendação de workflow adicional

## Exemplo de uso
Erro detectado: "TypeError: Cannot read property 'x' of undefined"
Ação: Gerar prompt para investigar onde a propriedade 'x' está sendo acessada sem validação
