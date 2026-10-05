# Relatório de Conclusão — Fase 5: Sprint 3 (Error Tracking + Sentry)

Este documento registra os detalhes da entrega e validação da Sprint 3 da Fase 5 (Observabilidade Enterprise).

## 1. Dependências Adicionadas

- **Backend**: Pacote NuGet `Sentry.AspNetCore` (versão 4.11.0) adicionado ao `OticaSaas.Api.csproj`.
- **Frontend**: Pacote NPM `@sentry/nextjs` (versão ^8.0.0) adicionado ao `package.json`.

---

## 2. Configurações Implementadas

### Backend
- **Configuração de Inicialização (`Program.cs`)**:
  - Integração do Sentry SDK usando `builder.WebHost.UseSentry()`.
  - Habilitação do `Debug = true` e `DiagnosticLogger` apenas em ambiente de `Development`.
  - **Filtro de PII**: `SendDefaultPii = false` garantindo que secrets, tokens e dados sensíveis de usuários nunca sejam enviados.
  - **Breadcrumbs**: Serilog integrado enviando logs significativos antes da exceção ocorrer (limite ajustado para no máximo 100 breadcrumbs para otimização de payload).
  - **Filtro de Exceções (`BeforeSend`)**:
    - Exclusão explícita de erros HTTP 4xx (400, 401, 403, 404).
    - Exclusão de exceções conhecidas de negócio e validação: `ValidationException`, `BusinessException`, `DomainException`, `UnauthorizedAccessException`, `OperationCanceledException` e `TaskCanceledException`.
- **Integração no Pipeline**:
  - Middleware `GlobalExceptionHandlerMiddleware` atualizado para capturar e enviar explicitamente exceções inesperadas (como HTTP 500) usando `SentrySdk.CaptureException(exception)`.
  - O middleware de Correlation ID enriquece o escopo ativamente com as tags `correlation_id`, `tenant_id`, e `user_id`.

### Frontend
- Criados arquivos de configuração padrão para Next.js:
  - `sentry.client.config.ts` (configurado para ignorar cancelamentos de requisição, erros de ResizeObserver e erros de navegação).
  - `sentry.server.config.ts`
  - `sentry.edge.config.ts`

---

## 3. Validação de Testes

- O script de validação de runtime `test-observability-sentry.ps1` foi executado e passou com **100% de sucesso (GREEN)**.
- O build de produção do backend .NET foi concluído com sucesso.
- O build de produção do frontend Next.js foi concluído com sucesso.
