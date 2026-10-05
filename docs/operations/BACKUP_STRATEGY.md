# Backup & Storage Retention Strategy

## 1. Overview
The database backup architecture is designed to protect customer data from hardware failure, human error, ransomware, and cloud outage. It utilizes automated cron workers, AES-256 cryptographic stream encryption, and secure offsite storage uploads.

---

## 2. Backup Lifecycle

```mermaid
graph TD
    A[Daily Cron Worker 02:00 UTC] --> B[Execute IDatabaseBackupProvider pg_dump]
    B --> C[Stream Encrypt via AES-256]
    C --> D[Calculate SHA-256 Checksum]
    D --> E[Upload via IBackupStorageProvider S3/Local]
    E --> F[Persist Metadata in backup_history]
    F --> G[Prune Old Backups via Retention Category Policy]
```

---

## 3. Storage Providers
The storage interface `IBackupStorageProvider` supports two pluggable modes configured via `BACKUP_STORAGE`:
1. **`local`**: Stores the encrypted files inside a secure directory on the host machine filesystem (`LOCAL_BACKUP_PATH`).
2. **`s3`**: Uploads the encrypted files directly to Amazon S3 or Cloudflare R2 bucket.

---

## 4. Encryption & Integrity
- **AES-256 Criptografia**: Files are encrypted on-the-fly using a stream cipher derived from `BACKUP_ENCRYPTION_KEY`. The 16-byte initialization vector (IV) is stored at the beginning of the backup file.
- **SHA-256 Checksum**: A cryptographic checksum of the encrypted backup file is calculated and saved in the database. During restores, the system downloads the file and validates the hash before attempting decryption to detect corrupt files or tampering attempts.

---

## 5. Retention & Pruning Policy
After a scheduled backup successfully completes, the worker prunes obsolete files based on the category:
- **Daily (`daily`)**: Retains the last 7 backups.
- **Weekly (`weekly`)**: Retains the last 4 backups.
- **Monthly (`monthly`)**: Retains the last 12 backups.
- **Manual (`manual`)**: Kept indefinitely or deleted manually.
