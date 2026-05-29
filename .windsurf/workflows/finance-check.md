---
description: Audit financial risks for billing, subscriptions, and Asaas integration
---

1. Verificar processamento de vencimentos:
   - Mensalidades vencidas processadas
   - Notificações enviadas
2. Validar trial/grace period:
   - Trial expirado detectado
   - Grace period respeitado
3. Checar bloqueio por inadimplência:
   - Bloqueio aplicado quando devido
   - Serviço suspenso corretamente
4. Validar webhooks Asaas:
   - Webhooks configurados
   - Webhooks tratados corretamente
   - Pagamento confirmado ativa serviço
5. Verificar duplicidade:
   - Cobrança duplicada
   - Competência duplicada
6. Checar competências:
   - Competência única por período
   - Cálculo correto
7. Validar refunds:
   - Refund processado
   - Estorno aplicado
8. Verificar cálculo de mudança de plano:
   - Diferença calculada
   - Prorrateio correto
9. Testar ativação de serviço:
   - Serviço ativado após pagamento
   - Acesso liberado
10. Entregar relatório com:
    - Riscos financeiros encontrados
    - Severidade (critical/high/medium)
    - Processos que precisam ajuste
    - Validações que precisam ser adicionadas
    - Impacto no fluxo de receita
