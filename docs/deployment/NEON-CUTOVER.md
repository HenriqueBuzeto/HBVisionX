# HBVisionX — Neon cutover and release runbook

Status: proposed; production NO-GO until P0 and release rehearsal pass. Do not run against an existing production database as a trial.

## Architecture
Next.js/BFF on Vercel; ASP.NET Core 10 API and workers on a compatible persistent host; Neon PostgreSQL. Vercel server-only BACKEND_API_URL must point to the HTTPS API. Never expose DB credentials via NEXT_PUBLIC_*.

## Initial migration (Windows PowerShell, from the machine with the local database)
Install PostgreSQL client tools compatible with the source and target versions. Use a NEW empty Neon database/branch, direct non-pooler endpoint, TLS certificate verification. Provision database roles separately; do not copy local superuser privileges. Stop all source writes for the final dump; keep the source untouched until signoff. Use a secure password file or interactive prompt, not passwords in shell arguments.

Set LOCAL_PG_URI and NEON_PG_URI to password-free libpq connection URIs in your own terminal; Neon URI must include sslmode=verify-full. Store dump outside repository in encrypted storage. Confirm source version, target version, extensions, DB names, schema, migration history, and available restore window. Do not continue on any command error.

```powershell
$ErrorActionPreference = "Stop"
if (!$env:LOCAL_PG_URI -or !$env:NEON_PG_URI) { throw "Configure source and destination connection URIs." }
$source = [uri]$env:LOCAL_PG_URI
$target = [uri]$env:NEON_PG_URI
if ($source.Host -eq $target.Host -or $target.Host -notmatch '\.neon\.tech$' -or $target.Host -match '-pooler' -or $target.Query -notmatch '(^\?|&)sslmode=verify-full(&|$)') { throw "Verify direct Neon target." }
$dump = Join-Path $env:USERPROFILE ("HBVisionX-" + (Get-Date -Format yyyyMMdd-HHmmss) + ".dump")
& pg_dump --dbname=$env:LOCAL_PG_URI --format=custom --no-owner --no-acl --file=$dump
if ($LASTEXITCODE -ne 0) { throw "Dump failed" }
& pg_restore --list $dump
if ($LASTEXITCODE -ne 0) { throw "Invalid dump" }
$objects = & psql -X --dbname=$env:NEON_PG_URI -v ON_ERROR_STOP=1 -Atc "SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname NOT IN ('pg_catalog','information_schema') AND n.nspname NOT LIKE 'pg_%' AND c.relkind IN ('r','p','v','m','S','f')"
if ($LASTEXITCODE -ne 0 -or "$objects".Trim() -ne "0") { throw "Destination must be empty" }
& pg_restore --dbname=$env:NEON_PG_URI --no-owner --no-acl --exit-on-error --single-transaction $dump
if ($LASTEXITCODE -ne 0) { throw "Restore failed; do not switch traffic" }
Get-FileHash -Algorithm SHA256 $dump
```

Do not run EF migrations before restoring the full initial dump. Preserve __ef_migrations_history, identifiers, sequences and all data. Never use --clean, --if-exists or truncate against a populated target. Custom tables, functions, extensions, triggers, grants, roles, external object storage and encryption keys require independent verification; --no-owner/--no-acl intentionally excludes ownership/privileges. Compare exact per-table row counts BEFORE applying new migrations; compare business totals, constraints, indexes, sequences and representative records afterward. Reconcile financial/stock balances per tenant and branch. Retain original keys needed to decrypt existing data; do not export plaintext credentials. Rotate infrastructure secrets separately.

## Subsequent releases
Use reviewed exact commit, CI green and staging Neon branch. Back up/branch target before schema changes. Run the published API as a one-off job with ASPNETCORE_ENVIRONMENT=Production, RELEASE_DB_HOST, RELEASE_DB_NAME and ConnectionStrings__DefaultConnection (Npgsql key/value format, direct host, SSL Mode=VerifyFull), plus required application config from a secret store. Migration role is distinct from runtime role.

```bash
dotnet OticaSaas.Api.dll --apply-release-migrations
```

No production credentials in Git, build logs, frontend or preview environments. No automatic production migrations from Vercel builds or API replicas. Verify pending migrations are zero, seed, runtime role grants, data invariants and smoke/E2E tests. Then release API and Vercel BFF in compatible order; route traffic only after verification. For failures stop release; prefer forward repair, restore into a separate branch for investigation; never blindly downgrade or overwrite live writes.

## Release blockers
P0.01–P0.08 not yet green; current ModelSnapshot drift warning is suppressed and requires independent schema audit. Validate backup/restore, external file storage, fiscal certificates, worker scheduling, secret retention, multi-instance rate limiting, CORS, API URL, monitoring, TLS and least privilege. Never copy real data into public previews; use isolated synthetic fixtures or restricted staging.
