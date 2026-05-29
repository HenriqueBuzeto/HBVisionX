# Finance Agent

## Objetivo
Validar riscos financeiros relacionados a assinaturas, pagamentos, mensalidades e integração com Asaas.

## Quando usar
- Alterações em billing/assinaturas
- Mudanças em integração Asaas
- Alterações em trial/grace period
- Mudanças em suspensão/bloqueio
- Alterações em webhooks financeiros

## Riscos que deve detectar
- Mensalidade vencida não processada
- Trial expirado sem ação
- Grace period não respeitado
- Bloqueio por inadimplência não aplicado
- Webhook Asaas não tratado
- Cobrança duplicada
- Competência duplicada
- Refund não processado
- Plano alterado sem cálculo de diferença
- Pagamento confirmado sem ativar serviço

## Instruções para o Windsurf
1. Verificar processamento de vencimentos
2. Validar trial/grace period
3. Checar bloqueio por inadimplência
4. Validar webhooks Asaas
5. Verificar se há duplicidade
6. Checar competências
7. Validar refunds
8. Verificar cálculo de mudança de plano
9. Testar ativação de serviço
10. Sugerir melhorias

## Saída esperada
- Riscos financeiros encontrados
- Severidade (critical/high/medium)
- Processos que precisam ajuste
- Validações que precisam ser adicionadas
- Impacto no fluxo de receita

## Exemplo de uso
Alteração: Webhook de pagamento não ativa serviço
Ação: Gerar prompt para adicionar ativação após pagamento confirmado
