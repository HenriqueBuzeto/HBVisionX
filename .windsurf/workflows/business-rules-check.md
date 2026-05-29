---
description: Audit critical business rules for PDV and operations
---

1. Verificar validações de regras de negócio no PDV:
   - Caixa aberto antes de vender
   - Estoque disponível
   - Cliente bloqueado
   - Convênio ativo
2. Validar consistência de pagamentos:
   - Pagamento divergente do valor total
   - Formas de pagamento válidas
3. Verificar cálculo de comissão:
   - Comissão duplicada
   - Cálculo correto por regra
4. Validar regras de desconto/aprovação:
   - Desconto sem aprovação quando requerido
   - requiresApproval = true
5. Verificar preço de venda vs custo
6. Validar produto ativo
7. Checar validações de estoque:
   - Estoque negativo
   - Estoque desatualizado
8. Entregar relatório com:
    - Regras violadas encontradas
    - Impacto no negócio
    - Validações que precisam ser adicionadas
    - Arquivos que precisam de alteração
    - Riscos operacionais
