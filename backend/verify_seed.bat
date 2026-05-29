@echo off
echo Verificando dados inseridos no banco...
echo.

cd "C:\Program Files\PostgreSQL\18\bin"

psql -h localhost -p 5432 -U postgres -d otica_dev -f "c:\Users\HB Studio Dev\Documents\otica system\backend\verify_seed.sql"

echo.
pause
