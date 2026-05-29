# Otica AI Service

Microserviço Python (FastAPI) para IA no módulo CRM/Pós-venda do sistema de óticas.

## Funcionalidades

- `/ai/customer/summary` - Gera resumo de cliente com insights de perfil, satisfação e risco de churn
- `/ai/crm/classify-response` - Classifica sentimentos, intenções e urgência de mensagens de clientes
- `/ai/crm/generate-message` - Gera mensagens personalizadas para workflows de automação
- `/ai/campaign/suggest` - Sugere campanhas de marketing baseadas em segmentos de clientes

## Instalação

```bash
pip install -r requirements.txt
```

## Configuração

Copie `.env.example` para `.env` e configure suas variáveis de ambiente, especialmente a `OPENAI_API_KEY`.

## Execução

```bash
uvicorn app.main:app --reload --host 0.0.0.0 --port 8001
```

## API Documentation

- Swagger UI: http://localhost:8001/docs
- ReDoc: http://localhost:8001/redoc

## Autenticação

Use o header `X-API-Key` para autenticação interna entre o backend .NET e este serviço.
