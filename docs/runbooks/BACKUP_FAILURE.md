# Runbook: Backup Failure

## 1. Identificação do Incidente
- **Alerta**: `Critical: Backup Failure`
- **Sintomas**: Backups automáticos diários falhando com status `"Failed"`.

## 2. Mitigação
- Verifique se a variável de ambiente `BACKUP_ENCRYPTION_KEY` está ativa.
- Verifique se há espaço suficiente em disco para a gravação dos temporários.
- Rode um backup manual administrativo para testar o provedor de dump:
  ```powershell
  # Chamar endpoint de backup
  POST /admin-saas/backups/manual
  ```
