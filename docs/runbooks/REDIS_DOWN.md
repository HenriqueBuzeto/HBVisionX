# Runbook: Redis Down

## 1. Identificação do Incidente
- **Alerta**: `Critical: Redis Down`
- **Sintomas**: Falha no armazenamento de sessões administrativas e expiração de cache.

## 2. Diagnóstico
- Verificar o estado do serviço Redis:
  ```powershell
  Get-Service -Name redis*
  ```

## 3. Mitigação
- Tente reiniciar o serviço Redis:
  ```powershell
  Restart-Service -Name redis*
  ```
- O backend está configurado com fallback automático para bypass de cache caso o Redis esteja indisponível, mitigando queda imediata das APIs do ERP.
