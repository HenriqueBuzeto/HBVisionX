# Runbook: Migration Incident

## 1. Identificação do Incidente
- **Alerta**: `Critical: Migration Failure`
- **Sintomas**: Erros no pipeline do Transfer Engine ou registros retidos de forma persistente em quarentena.

## 2. Mitigação
- Verifique os relatórios lidos de Dry-run e quarentena no projeto.
- Certifique-se de que os dados de quarentena não violam chaves estrangeiras.
- Em caso de quebra produtiva catastrófica, execute o Rollback a partir do ponto de restauração gerado antes do go-live.
