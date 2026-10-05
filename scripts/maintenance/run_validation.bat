@echo off
echo Running Backend Build...
dotnet build "c:\Users\HB Studio Dev\Documents\otica system\backend\OticaSaas.sln" --no-restore > build.log 2>&1
echo Build Exit Code: %errorlevel% >> build.log

echo Running Backend Tests...
dotnet test "c:\Users\HB Studio Dev\Documents\otica system\backend\OticaSaas.sln" --no-build > test.log 2>&1
echo Test Exit Code: %errorlevel% >> test.log

echo Running Frontend Typecheck...
cd "c:\Users\HB Studio Dev\Documents\otica system"
call npm run typecheck > typecheck.log 2>&1
echo Typecheck Exit Code: %errorlevel% >> typecheck.log

echo Running Frontend Lint...
call npm run lint > lint.log 2>&1
echo Lint Exit Code: %errorlevel% >> lint.log

echo Running Frontend Build...
call npm run build > frontend_build.log 2>&1
echo Frontend Build Exit Code: %errorlevel% >> frontend_build.log

echo All done.
