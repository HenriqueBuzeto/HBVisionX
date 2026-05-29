---
description: Audit fiscal risks for NFC-e, NF-e, and SEFAZ integration
---

1. Verificar configuração de série/número:
   - Série configurada por tenant/branch
   - Número sequencial válido
2. Validar CSC (Código de Segurança do Contribuinte):
   - CSC atual e não expirado
   - CSC configurado por ambiente
3. Checar provider configurado:
   - Focus ou outro provider
   - Credenciais válidas
4. Validar NCM/CFOP dos produtos:
   - NCM obrigatório
   - CFOP correto por operação
5. Verificar pagamentos válidos para NFC-e/NF-e:
   - Formas de pagamento aceitas
   - Valores corretos
6. Testar integração Focus/Sefaz:
   - Preflight funcionando
   - Comunicação estável
7. Validar XML/DANFE:
   - XML válido
   - DANFE gerado corretamente
8. Checar tratamento de rejeições:
   - Rejeições da SEFAZ tratadas
   - Mensagens claras para usuário
9. Validar cancelamentos:
   - Cancelamento autorizado
   - Protocolo válido
10. Entregar relatório com:
    - Riscos fiscais encontrados
    - Severidade (critical/high/medium)
    - Configurações que precisam ajuste
    - Validações que precisam ser adicionadas
    - Impacto na conformidade fiscal
