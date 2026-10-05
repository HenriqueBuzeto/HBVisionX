# DEV_COMMANDS.md
Comandos oficiais do projeto Otica SaaS

## Backend

### Iniciar Backend
```powershell
dotnet run --project ".\backend\src\OticaSaas.Api\OticaSaas.Api.csproj" --urls "http://localhost:7000"
```

### Iniciar Backend (sem worker fiscal - recomendado para desenvolvimento)
O worker fiscal está desabilitado por padrão em `appsettings.Development.json`. Para reabilitar:
```powershell
# Editar backend/src/OticaSaas.Api/appsettings.Development.json
# Mudar "FiscalJobs:Enabled" para true
dotnet run --project ".\backend\src\OticaSaas.Api\OticaSaas.Api.csproj" --urls "http://localhost:7000"
```

### Build Backend
```powershell
dotnet build ".\backend\src\OticaSaas.Api\OticaSaas.Api.csproj"
```

### Rodar Migration
```powershell
dotnet ef database update `
  --project ".\backend\src\OticaSaas.Infrastructure\OticaSaas.Infrastructure.csproj" `
  --startup-project ".\backend\src\OticaSaas.Api\OticaSaas.Api.csproj"
```

### Criar Migration
```powershell
dotnet ef migrations add NomeDaMigration `
  --project ".\backend\src\OticaSaas.Infrastructure\OticaSaas.Infrastructure.csproj" `
  --startup-project ".\backend\src\OticaSaas.Api\OticaSaas.Api.csproj"
```

## Frontend

### Iniciar Frontend
```powershell
cd frontend
npm run dev
```

### Build Frontend
```powershell
cd frontend
npm run build
```

### Typecheck Frontend
```powershell
cd frontend
npm run typecheck
```

## Observações

- **Sempre** usar `--project` para comandos do backend
- **Nunca** rodar `dotnet run` na raiz do projeto
- O backend roda em `http://localhost:7000`
- O frontend roda em `http://localhost:3000` (configuração padrão)
