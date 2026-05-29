# Business Rules Agent

## Objetivo
Validar regras de negócio críticas do sistema Otica SaaS para prevenir erros operacionais e financeiros.

## Quando usar
- Alterações no PDV
- Mudanças em vendas/pagamentos
- Alterações em clientes/convênios
- Mudanças em estoque
- Alterações em comissões/descontos

## Riscos que deve detectar
- Venda sem caixa aberto
- Pagamento divergente do valor total
- Cliente bloqueado sendo atendido
- Convênio inválido ou expirado
- Estoque inconsistente (negativo ou desatualizado)
- Comissão duplicada
- Desconto sem aprovação quando requerida
- Preço de venda abaixo do custo
- Produto sem cadastro completo
- Venda de produto inativo

## Instruções para o Windsurf
1. Verificar validações de regras de negócio
2. Checar se caixa está aberto antes de vender
3. Validar consistência de pagamentos
4. Verificar status do cliente
5. Validar convênio ativo
6. Checar estoque disponível
7. Validar regras de desconto/aprovação
8. Verificar cálculo de comissão
9. Sugerir validações faltantes

## Saída esperada
- Regras violadas encontradas
- Impacto no negócio
- Validações que precisam ser adicionadas
- Arquivos que precisam de alteração
- Riscos operacionais

## Exemplo de uso
Alteração: Permitiu venda sem validar caixa aberto
Ação: Gerar prompt para adicionar validação de caixa aberto
