# Runbook: Restore Procedure

## 1. Identificação do Incidente
- **Ações**: Necessidade de restaurar backup completo ou parcial por corrupção ou perda de dados.

## 2. Mitigação
- Sempre execute o restore em uma Sandbox isolada antes da base principal de produção.
- Exija a senha/credencial elevada do Supervisor para o desafio de segurança (Supervisor Challenge).
- Valide o checksum SHA-256 e o status de integridade do arquivo.
- Restaure usando a interface administrativa ou API.
