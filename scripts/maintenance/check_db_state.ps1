Add-Type -Path "backend/src/OticaSaas.Api/bin/Debug/net10.0/Npgsql.dll"
$connString = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=otica"
$conn = New-Object Npgsql.NpgsqlConnection($connString)
try {
    $conn.Open()
    Write-Output "DATABASE CONNECTION SUCCESS: $($conn.Database) on $($conn.Host)"
    
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = 'SELECT "MigrationId" FROM "__ef_migrations_history" ORDER BY "MigrationId" DESC LIMIT 15;'
    $reader = $cmd.ExecuteReader()
    Write-Output "--- LAST 15 MIGRATIONS IN DB ---"
    while ($reader.Read()) {
        Write-Output $reader.GetString(0)
    }
    $reader.Close()
}
finally {
    $conn.Close()
}
