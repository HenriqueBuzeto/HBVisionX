# Runbook: Disaster Recovery

## 1. Identificação do Incidente
- **Ações**: Recuperação de desastres catastróficos no Datacenter ou falhas globais do ecossistema.

## 2. Mitigação
- Ative o plano de Disaster Recovery roteando o tráfego para a base secundária (Read Replica ou Servidor de Failover).
- Restaure o último backup diário arquivado em storage S3 externo e execute a verificação estrutural automática em Sandbox para certificar sanidade antes de expor aos tenants.
