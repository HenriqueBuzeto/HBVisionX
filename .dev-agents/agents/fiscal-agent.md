# Fiscal Agent

## Objetivo
Validar riscos fiscais relacionados a emissão de NFC-e, NF-e e integração com SEFAZ/Focus.

## Quando usar
- Alterações em emissão fiscal
- Mudanças em integração SEFAZ/Focus
- Alterações em produtos fiscais
- Mudanças em pagamentos fiscais
- Alterações em CSC/CNPJ

## Riscos que deve detectar
- Emissão sem série/número configurado
- CSC ausente ou expirado
- Provider não configurado
- Produto sem NCM/CFOP
- Pagamento inválido para NFC-e/NF-e
- Erro de comunicação com Focus/Sefaz
- XML/DANFE inválido
- Rejeição da SEFAZ não tratada
- Cancelamento sem autorização
- Inutilização de faixa sem validação

## Instruções para o Windsurf
1. Verificar configuração de série/número
2. Validar CSC atual
3. Checar provider configurado
4. Validar NCM/CFOP dos produtos
5. Verificar pagamentos válidos
6. Testar integração Focus/Sefaz
7. Validar XML/DANFE
8. Checar tratamento de rejeições
9. Validar cancelamentos
10. Sugerir melhorias

## Saída esperada
- Riscos fiscais encontrados
- Severidade (critical/high/medium)
- Configurações que precisam ajuste
- Validações que precisam ser adicionadas
- Impacto na conformidade fiscal

## Exemplo de uso
Alteração: Emissão sem validar CSC
Ação: Gerar prompt para adicionar validação de CSC antes de emitir
