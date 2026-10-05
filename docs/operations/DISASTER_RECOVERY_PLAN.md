# Disaster Recovery & Incident Plan

## 1. Objectives & Metrics
- **RPO (Recovery Point Objective)**: **24 Hours** (maximum data loss target). Since backups run daily at 02:00 UTC, the worst-case scenario is losing the work done during the day before the next scheduled run.
- **RTO (Recovery Time Objective)**: **< 1 Hour** (maximum target duration to restore service).

---

## 2. Emergency Recovery Flows

### 2.1. Dynamic API-Driven Restore
When the server is online but a database corruption or bad migration occurs, administrators can trigger the restore via the endpoint:
- **Endpoint**: `POST /api/admin/backup/restore`
- **Request Body**:
  ```json
  {
    "backupId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
  }
  ```
- **Flow**:
  1. The system downloads the encrypted file from offsite S3/R2 storage.
  2. Verifies the SHA-256 checksum to ensure transfer integrity.
  3. Decrypts the file using `BACKUP_ENCRYPTION_KEY`.
  4. Runs `pg_restore` (locally or via Docker) to clean the database and apply the backup.

### 2.2. Manual Recovery Command Line
If the API is completely down, follow these manual steps to restore the database:

1. **Download the Backup File**: Download the `.enc` file from the S3 bucket or local folder.
2. **Decrypt the File**: Use a utility or script to decrypt the file using the `BACKUP_ENCRYPTION_KEY` (AES-256).
3. **Execute Restore**:
   - If running via Docker:
     ```bash
     docker exec -i otica_postgres pg_restore -U hbotica -d otica_db --clean --if-exists < decrypted_backup.dump
     ```
   - If running locally:
     ```bash
     pg_restore --host=localhost --username=postgres --dbname=otica_dev --clean --if-exists decrypted_backup.dump
     ```
4. **Restart Services**: Restart the API to clean cached DB models and ensure the health endpoints are online.
