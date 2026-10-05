# Relatório de Conclusão — Fase 5: Sprint 2 (Logging Estruturado e Correlação)

Este documento registra a conclusão e validação da Sprint 2 da Fase 5 (Observabilidade Enterprise).

## 1. Dependências Adicionadas
Foram incluídos no arquivo do projeto `OticaSaas.Api.csproj` os pacotes oficiais do Serilog:
- `Serilog.AspNetCore` (versão 9.0.0)
- `Serilog.Sinks.File` (versão 6.0.0)

---

## 2. Middlewares Desenvolvidos

### `CorrelationIdMiddleware`
- **Path**: `backend/src/OticaSaas.Api/Middleware/CorrelationIdMiddleware.cs`
- **Fluxo**:
  1. Tenta recuperar o cabeçalho `X-Correlation-ID`.
  2. Valida o ID recuperado contra as regras de segurança (tamanho máximo de 100 caracteres, ausência de quebras de linha e sem caracteres de controle).
  3. Se for inválido ou ausente, gera um novo `Guid`.
  4. Armazena no contexto da requisição (`HttpContext.Items["CorrelationId"]`).
  5. Envia na resposta HTTP sob a chave `X-Correlation-ID`.
  6. Insere no escopo dinâmico do Serilog (`LogContext`).

### `RequestPerformanceMiddleware`
- **Path**: `backend/src/OticaSaas.Api/Middleware/RequestPerformanceMiddleware.cs`
- **Fluxo**:
  1. Mede o tempo decorrido de execução no pipeline.
  2. Se a requisição durar mais que 1500ms, registra um log de aviso (`Warning`) contendo: `DurationMs`, `Path`, `Method`, `CorrelationId`, `TenantId`, `UserId` e `StatusCode` de forma estruturada.
  3. Coleta os IDs de Tenant e Usuário de maneira segura ("best effort") sem disparar exceções caso a rota seja pública ou não autenticada.

---

## 3. Configurações de Segurança e Retenção
- **Segurança Crítica**: Os logs gravados contêm apenas dados estruturados de fluxo. É garantida a ausência de dados confidenciais (tokens JWT, senhas de login, etc.).
- **Retenção de Arquivos**: O Serilog foi configurado no `Program.cs` com rotação diária (`RollingInterval.Day`) e limite de retenção de 30 arquivos diários. O limite físico de tamanho por arquivo foi definido como 10 MB.

---

## 4. Validação de Testes

- O script de validação de runtime `test-observability-logging.ps1` foi executado e passou com **100% de sucesso (GREEN)**.
- O build de produção do backend .NET foi concluído com sucesso.
