const { execSync } = require('child_process');
const path = require('path');

const psql = 'C:\\Program Files\\PostgreSQL\\18\\bin\\psql.exe';
const pg_restore = 'C:\\Program Files\\PostgreSQL\\18\\bin\\pg_restore.exe';
const env = { ...process.env, PGPASSWORD: 'otica' };
const dumpFile = path.resolve(__dirname, '../../backups/hbvx_gate10c_backup.dump');

console.log('1. Dropping existing restore database if any...');
execSync(`"${psql}" -h localhost -p 5432 -U postgres -c "DROP DATABASE IF EXISTS hbvx_gate10c_restore;"`, { env, stdio: 'inherit' });

console.log('2. Creating empty restore database...');
execSync(`"${psql}" -h localhost -p 5432 -U postgres -c "CREATE DATABASE hbvx_gate10c_restore;"`, { env, stdio: 'inherit' });

console.log('3. Running pg_restore with --exit-on-error --single-transaction -v...');
const start = Date.now();
try {
  execSync(`"${pg_restore}" -h localhost -p 5432 -U postgres -d hbvx_gate10c_restore --exit-on-error --single-transaction -v "${dumpFile}"`, { env, stdio: 'inherit' });
  const duration = (Date.now() - start) / 1000;
  console.log(`RESTORE_SUCCESS! Duration: ${duration.toFixed(2)}s`);
} catch (err) {
  console.error('RESTORE_FAILED:', err);
  process.exit(1);
}
