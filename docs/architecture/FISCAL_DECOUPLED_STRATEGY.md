# FISCAL_DECOUPLED_STRATEGY.md

**Created:** 2026-06-02  
**Type:** Architecture Documentation  
**Status:** COMPLETED  

---

## 1. Overview

Este documento descreve a estratégia de desacoplamento do módulo fiscal do sistema de PDV, permitindo que o sistema operacional funcione independentemente da integração com SEFAZ.

---

## 2. Objetivo

Permitir que o sistema PDV + Caixa + Estoque opere de forma autônoma, sem depender de integração fiscal externa, enquanto prepara a infraestrutura para futura ativação do módulo fiscal.

---

## 3. Arquitetura Desacoplada

### 3.1 Separação de Responsabilidades

```
┌─────────────────────────────────────────────────────────────┐
│                     PDV Operacional                         │
│  (Vendas, Caixa, Estoque, Pagamentos)                      │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│               Documento Fiscal Interno                       │
│  (Criado automaticamente, sem transmissão)                   │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│              Feature Flag FiscalEnabled                      │
│  (Controla criação de FiscalJob)                            │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
                    [Se FiscalEnabled = true]
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                   FiscalJob Queue                            │
│  (Worker processa transmissão para SEFAZ)                    │
└─────────────────────────────────────────────────────────────┘
```

### 3.2 Componentes

#### 3.2.1 FiscalDocument (Entidade)

**Tabela:** `fiscal_documents`

**Campos:**
- `id`: Guid
- `tenant_id`: Guid
- `branch_id`: Guid
- `sale_id`: Guid
- `model`: string (nfce, nfe, municipal)
- `status`: string (pending_fiscal, pending_transmission, authorized, cancelled, rejected)
- `series`: string
- `number`: string (nullable até transmissão)
- `issue_date`: DateTimeOffset
- `total_amount`: decimal

**Status `pending_fiscal`:**
- Documento criado internamente
- Nenhuma integração com SEFAZ
- Aguarda ativação do módulo fiscal

#### 3.2.2 FiscalJob (Entidade)

**Tabela:** `fiscal_jobs`

**Campos:**
- `id`: Guid
- `tenant_id`: Guid
- `branch_id`: Guid
- `fiscal_document_id`: Guid
- `status`: string (pending_transmission, processing, completed, failed, cancelled)
- `provider`: string (municipal, nfe, nfce)
- `mode`: string (production, homologation)
- `created_at`: DateTimeOffset
- `updated_at`: DateTimeOffset

**Criação condicional:**
- Criado apenas se `FiscalEnabled = true`
- Se `FiscalEnabled = false`, não cria job
- Job fica em `pending_transmission` até worker processar

#### 3.2.3 TenantFeatures (Entidade)

**Tabela:** `tenant_features`

**Campos de fiscal:**
- `fiscal_enabled`: bool (default: false)
- `fiscal_provider`: string (nullable)
- `fiscal_mode`: string (nullable)

**Migration:** `20260602125701_AddFiscalFeatureFlagsToTenantFeatures`

---

## 4. Fluxo Fiscal Desacoplado

### 4.1 Criação de Documento Fiscal

**Local:** `SaleCompletionService.CreateInternalFiscalDocumentAsync`

**Passo a passo:**

1. **Verificar idempotência**
   - Busca FiscalDocument existente para a venda
   - Se existe, skip

2. **Ler feature flags**
   - Busca TenantFeatures
   - Lê FiscalEnabled, FiscalProvider, FiscalMode

3. **Criar FiscalDocument**
   - Status: `pending_fiscal`
   - Model: `nfce` (padrão PDV)
   - Number: null (será atribuído na transmissão)

4. **Criar FiscalDocumentItems**
   - Copia itens da venda
   - Preserva quantidades e valores

5. **Criar FiscalDocumentEvent**
   - EventType: `created`
   - Description: "Documento fiscal criado internamente (pendente transmissão)"

6. **Criar FiscalJob (condicional)**
   - Se `FiscalEnabled = true`:
     - Cria FiscalJob com status `pending_transmission`
     - Worker processará transmissão
   - Se `FiscalEnabled = false`:
     - Não cria FiscalJob
     - Documento fica em `pending_fiscal` indefinidamente

### 4.2 Ativação do Módulo Fiscal

**Para ativar integração fiscal:**

1. Atualizar `TenantFeatures`:
   ```sql
   UPDATE tenant_features 
   SET fiscal_enabled = true,
       fiscal_provider = 'nfce',
       fiscal_mode = 'homologation'
   WHERE tenant_id = 'xxx';
   ```

2. Worker processará FiscalJobs pendentes:
   - Jobs com status `pending_transmission`
   - Transmitirá para SEFAZ
   - Atualizará status do FiscalDocument

3. Documentos antigos (`pending_fiscal`):
   - Necessitarão processamento manual
   - Ou criação de job manual para transmissão

---

## 5. Regras de Negócio

### 5.1 Venda sem Fiscal

**Permitido:** Sim

**Comportamento:**
- Venda completa normalmente
- FiscalDocument criado com status `pending_fiscal`
- FiscalJob não criado
- Documento fica pendente indefinidamente

**Limitações:**
- Não gera NFC-e/NFe legal
- Cliente não recebe documento fiscal
- Pode ser necessário emissão manual posterior

### 5.2 Venda com Fiscal

**Permitido:** Sim (se FiscalEnabled = true)

**Comportamento:**
- Venda completa normalmente
- FiscalDocument criado com status `pending_fiscal`
- FiscalJob criado com status `pending_transmission`
- Worker processa transmissão
- Documento muda de status conforme progresso

**Cenário de falha:**
- Se SEFAZ falhar, job fica em `failed`
- Venda não é cancelada
- Documento fica em status de erro
- Necessário retratamento manual

### 5.3 Idempotência Fiscal

**Regra:**
- FiscalDocument não pode ser duplicado para mesma venda
- Constraint única: `(tenant_id, sale_id)`

**Validação:**
- Antes de criar, verifica se já existe
- Se existe, skip criação

---

## 6. Worker Fiscal (Futuro)

**Não implementado nesta sprint.**

**Especificação futura:**

1. **Job Queue**
   - Poll FiscalJobs com status `pending_transmission`
   - Processa jobs por tenant
   - Respeita rate limiting

2. **Provider Integration**
   - Integração com provider fiscal (NFC-e/NFe)
   - Transmissão para SEFAZ
   - Tratamento de erros e retry

3. **Status Updates**
   - Atualiza FiscalDocument status
   - Atualiza FiscalJob status
   - Cria FiscalDocumentEvents

4. **Error Handling**
   - Retry automático com backoff
   - Limite de tentativas
   - Notificação de erro

---

## 7. Migração de Documentos Antigos

**Para ativar fiscal em tenant com vendas antigas:**

**Opção 1: Emissão manual**
- Emitir documentos manualmente via SEFAZ
- Inserir FiscalDocument com status `authorized`
- Não criar FiscalJob

**Opção 2: Emissão via sistema**
- Criar FiscalJob manual para cada venda
- Worker processará emissão
- Pode ter limitações de SEFAZ (prazo de emissão)

**Opção 3: Não emitir**
- Documentos ficam em `pending_fiscal`
- Considerados como "emitidos em momento anterior"
- Não impactam operação atual

---

## 8. Validações

### 8.1 Validações na Criação

- ✅ Venda existe
- ✅ Venda está em status `completed`
- ✅ TenantFeatures existe
- ✅ FiscalJob não duplicado (se FiscalEnabled = true)

### 8.2 Validações na Transmissão (futuro)

- ✅ FiscalDocument em status `pending_fiscal`
- ✅ TenantFeatures com FiscalEnabled = true
- ✅ Provider configurado
- ✅ Certificado digital válido
- ✅ Sequência de numeração disponível

---

## 9. Monitoramento

### 9.1 Métricas

- Quantidade de documentos por status
- Quantidade de jobs pendentes
- Taxa de sucesso de transmissão
- Tempo médio de transmissão

### 9.2 Alertas

- FiscalJobs com status `failed` > X
- Documentos em `pending_fiscal` há mais de Y dias
- Worker não processando jobs há mais de Z minutos

---

## 10. Segurança

### 10.1 Permissões

- `fiscal.view`: Visualizar documentos fiscais
- `fiscal.manage`: Gerenciar configurações fiscais
- `fiscal.emit`: Emitir documentos fiscais
- `fiscal.cancel`: Cancelar documentos fiscais

### 10.2 Auditoria

- Todas as mudanças em FiscalDocument
- Todas as mudanças em FiscalJob
- Mudanças em TenantFeatures (fiscal_*)
- FiscalDocumentEvents para rastreabilidade

---

## 11. Referências

- [PDV_CAIXA_ESTOQUE_FLOW.md](./PDV_CAIXA_ESTOQUE_FLOW.md)
- [SALE_COMPLETION_TRANSACTION.md](./SALE_COMPLETION_TRANSACTION.md)
