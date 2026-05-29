@echo off
echo Executando script de seed do banco de dados...
echo.

cd "C:\Program Files\PostgreSQL\18\bin"

echo Executando script combinado de seed...
psql -h localhost -p 5432 -U postgres -d otica_dev -f "c:\Users\HB Studio Dev\Documents\otica system\backend\seed_combined.sql"
if %errorlevel% neq 0 (
    echo Erro ao executar script de seed
    pause
    exit /b 1
)

echo.
echo ============================================
echo Script de seed concluído com sucesso!
echo ============================================
pause
