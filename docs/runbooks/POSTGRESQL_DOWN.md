# Runbook: PostgreSQL Down

## 1. Identificação do Incidente
- **Alerta**: `Critical: PostgreSQL Down`
- **Sintomas**: Erros de conexão no backend (`Npgsql.PostgresException`), APIs falhando com erro 500.

## 2. Diagnóstico
- Verificar o estado do serviço PostgreSQL no servidor:
  ```powershell
  Get-Service -Name postgresql*
  ```

## 3. Mitigação Imediata
- Se o serviço estiver parado, inicie-o:
  ```powershell
  Start-Service -Name postgresql*
  ```
- Se não iniciar, consulte os logs do PostgreSQL localizados na pasta `data/pg_log/`.

## 4. Procedimento de Restauração de Emergência
- Se houver corrupção física do banco de dados, utilize a rotina de restore a partir do último backup válido criptografado:
  ```powershell
  # Exemplo de comando pg_restore
  pg_restore -U postgres -d otica_dev backup_file.dump
  ```
