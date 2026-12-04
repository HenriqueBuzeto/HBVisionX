# HB VISION X — LIBERAÇÃO OPERACIONAL DO 1º CLIENTE PILOTO
### Auditoria de Precificação, Governança, Disaster Recovery e Manual Operacional de 14 Dias

**Data:** 19 de Outubro de 2026  
**Ambiente:** Homologação E2E (`otica_homolog_e2e`) — PostgreSQL 18.3  
**Banco Preservado:** `otica_dev` (100% Intocado)  
**Status do Release Candidate:** **GO PARA PILOTO COMERCIAL CONTROLADO**

---

## 1. ESCLARECIMENTO DA PRECIFICAÇÃO DE REDES MISTAS (R$ 748,10 vs R$ 768,10)

### 1.1. Diagnóstico do Cenário
Na homologação do Gate 8 / E2E, a jornada executada foi:
1. **Competência Inaugural (Mês 1):** Contratação inicial isolada da Matriz (Plano Basic = R$ 299,00/mês). Fatura única emitida e liquidada.
2. **Expansão Posterior (Adição da Filial 02):** A filial foi adicionada como **segunda loja contratada** no plano Pro (preço base R$ 499,00). Por ser a 2ª posição no momento da adesão individual, recebeu o desconto progressivo de 10% (R$ 449,10).
   - Soma das faturas emitidas de forma incremental: **R$ 299,00 + R$ 449,10 = R$ 748,10**.

### 1.2. Comportamento no Ciclo de Renovação Global da Rede
Quando o motor `NetworkProgressiveDiscountEngine.Calculate()` processa a rede completa em conjunto (ex: renovação unificada da competência subsequente):
- A ordenação determinística prioriza a licença de maior valor para a posição 1 (preço integral):
  - **1ª Loja (Pro):** Preço cheio = **R$ 499,00** (0% desc.)
  - **2ª Loja (Basic):** Desconto de 10% = **R$ 269,10** (R$ 299,00 - 10%)
  - **Total Consolidado da Rede:** **R$ 768,10/mês**.

| Momento do Faturamento | Loja 1 | Loja 2 | Total da Fatura | Motivo / Regra Contratual |
|---|---|---|---|---|
| **Adesão Incremental (Passo a Passo)** | Basic: R$ 299,00 (1ª contratada) | Pro: R$ 449,10 (2ª contratada com 10%) | **R$ 748,10** | Faturas emitidas em momentos distintos de vigência. |
| **Renovação Global da Rede (Ciclo Unificado)** | Pro: R$ 499,00 (Prioridade Pro na 1ª vaga) | Basic: R$ 269,10 (10% na 2ª vaga) | **R$ 768,10** | Ordenação determinística de otimização de rede unificada. |

> **Garantia Contratual:** O sistema **nunca altera faturas históricas já emitidas**. Na renovação da competência unificada, o cálculo aplica a regra determinística com total clareza na discriminação dos itens da fatura enviada ao cliente.

---

## 2. SEGURANÇA E POLÍTICA DE GATEWAYS (ASAAS & INFINITEPAY)

### 2.1. Asaas (Homologado em Sandbox)
- **Autenticação de Webhook:** Cabeçalho `asaas-access-token` comparado contra o token de webhook configurado no ambiente (`Asaas:WebhookAccessToken`).
- **Validação de Valor:** Se o token for inválido, rejeita com HTTP 401 imediatamente.
- **Idempotência:** Deduplicação estrita via tabela `payment_webhook_events` por `(provider, event_id)`.

### 2.2. InfinitePay (Proteção Reforçada e Restrições)
- **Autenticação:** Validação de token secreto nos cabeçalhos `x-webhook-token` ou `infinitepay-signature`.
- **Validação de Valor & Anti-Divergência:** Implementada checagem que compara o valor recebido no payload com o valor cadastrado na fatura (`invoice.Amount`). Divergências superiores a R$ 0,05 barram a liquidação com erro HTTP 400.
- **Diretriz de Operação para o Piloto:** As mensalidades do cliente piloto serão liquidadas via **Pix ou Boleto supervisionado no Control Plane**. A conciliação automática via webhook só processará eventos que passem na tripla validação (Token + Idempotência + Valor idêntico).

### 2.3. Esclarecimento Sobre Pix Automático
- O Pix Automático está regulamentado pelo Banco Central do Brasil desde meados de 2025.
- A restrição no HB Vision X é **exclusivamente técnica e operacional do provedor**: não há convênio bancário homologado em ambiente de produção para este tenant.
- Portanto, **permanece marcado como `BLOCKED / DESABILITADO`** no catálogo comercial do piloto.

---

## 3. SEGUNDO FATOR (MFA) OBRIGATÓRIO PARA O CONTROL PLANE

- Em [`AdminAuthController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/AdminSaas/AdminAuthController.cs):
  - **Bloqueio Compulsório:** Qualquer administrador interno com `MfaEnabled == false` tem o login bloqueado com **HTTP 403 Forbidden** e instrução de ativação obrigatória (`mfaEnrollmentNeeded: true`).
  - **Validação do Desafio:** Para administradores com MFA habilitado, o login exige código TOTP numérico de 6 dígitos. Sem o código ou com código inválido, a emissão do token JWT administrativo é negada.
  - **Auditoria:** Falhas e exigências de MFA são registradas em `internal_admin_audit_logs`.

---

## 4. DISASTER RECOVERY & LIMITES REAIS DE RPO/RTO

- **Medição em Homologação:** Geração de backup comprimido, criptografia AES-256 e validação de hash SHA-256 executada em **4 segundos**.
- **Definição Clara de Limites:**
  - **RTO Operacional (Recovery Time Objective):** Estimado em **15 a 20 minutos** para restauração completa de um dump físico criptografado de até 50 GB.
  - **RPO Operacional (Recovery Point Objective):**
    - Em regime de backups diários: RPO de **24 horas**.
    - Para atingir RPO de **1 hora** em produção, é indispensável a ativação de **Continuous Archiving de WALs** (`archive_command` / pgBackRest) no PostgreSQL da infraestrutura comercial.

---

## 5. ROTEIRO OPERACIONAL DOS 14 DIAS DE PILOTO COMERCIAL

| Dia | Fase do Piloto | Ações Operacionais Supervisionadas | Responsável |
|---|---|---|:---:|
| **Dia 1** | Onboarding & Contrato | Cadastro da Razão Social, CNPJ e matriz via `/admin-saas/tenants`. Geração e aceite do contrato digital `CTR-2026-PILOT-01` no plano Basic ou Pro. | Suporte & Comercial |
| **Dia 2** | Credenciamento & Acesso | Criação dos usuários administradores da ótica, definição de perfis de operador e conferência do primeiro faturamento supervisionado via Pix. | Suporte Técnico |
| **Dia 3** | Configuração de Loja | Cadastro de fornecedores, marcas e catálogo inicial de armações, lentes e produtos no estoque. | Suporte Assistido |
| **Dia 4** | Abertura de Caixa e PDV | Treinamento da equipe de frente de loja: abertura de turno, suprimento de caixa e emissão de orçamentos. | Equipe da Ótica |
| **Dia 5** | Primeiras Vendas Reais | Realização de vendas assistidas com conferência de baixa automática de saldo no Kardex de estoque. | Equipe da Ótica + Suporte |
| **Dias 6–7** | Acompanhamento Operacional | Auditoria de conciliação de caixa e validação da inexistência de erros de concorrência ou queries lentas. | Suporte Técnico |
| **Dias 8–10** | Rotinas Financeiras | Registro de contas a pagar, recebíveis de cartão e emissão de relatórios de fechamento de turno. | Financeiro da Ótica |
| **Dias 11–13** | Avaliação de Estabilidade | Verificação dos backups diários automáticos e integridade dos dados de vendas e estoque. | Infraestrutura SaaS |
| **Dia 14** | Fechamento Comercial | Reunião de avaliação do piloto, validação de satisfação e formalização da continuidade comercial do plano. | Comercial & CEO |

---

## 6. CHECKLIST DIÁRIO DE SUPERVISÃO TÉCNICA (0/7)

```markdown
[ ] 1. Autenticação administrativa com MFA ativa e sem alertas de segurança
[ ] 2. Disponibilidade da API e do Next.js sem erros 5xx nos logs de observabilidade
[ ] 3. Vendas e movimentações de estoque refletidas com exatidão no Kardex
[ ] 4. Cobranças e comprovantes conferidos sem duplicidades financeiras
[ ] 5. Execução do dump diário criptografado com checksum íntegro
[ ] 6. Isolamento estrito: nenhum dado cruzado entre o piloto e outros testes
[ ] 7. Registro de dúvidas e chamados do cliente piloto documentados
```

---

## 7. HOMOLOGAÇÃO DA GESTÃO DE DESCONTOS ENTERPRISE E BONIFICAÇÃO (0% A 100%)

### 8.1. Auditoria dos Requisitos Homologados

| Requisito Comercial / Segurança | Situação Anterior | Implementação Realizada & Homologada | Status |
|---|---|---|:---:|
| **Aprovação Real de 100% por Supervisor** | Digitação de UUID do supervisor em campo aberto | Desafio criptográfico com credenciais ativas (`SupervisorApprovalService.ChallengeAsync`). O supervisor precisa fornecer email e senha próprios. | **PASS** |
| **Anti-Autoaprovação** | Possível se o solicitante informasse seu próprio ID | Bloqueio estrito no backend (`challengeResult.SupervisorUserId != actorUserId`). Rejeição imediata com HTTP 403 Forbidden. | **PASS** |
| **Alçadas Granulares de Desconto** | Reutilizava `admin.tenants.manage_status` | Permissão canônica `admin.finance.commercial_discount` (até 20%) e `admin.finance.custom_discount` (21% a 99%). Descontos de 100% exigem alçada customizada + aprovação real de supervisor. | **PASS** |
| **Contabilidade de Gratuidade (100%)** | Status `paid` com `Provider = "internal_complimentary"` | Introdução do campo `SettlementClassification = "full_complimentary"`. Fatura emitida com `Amount = R$ 0,00`, `FinalAmount = R$ 0,00`. Recebimento bancário real = R$ 0,00. Nenhuma cobrança externa gerada. | **PASS** |
| **Métricas do CEO sem Distorção** | Risco de inflar receita bancária com gratuidades | Query de métricas (`GetCeoMetrics`) soma apenas faturas onde `SettlementClassification != "full_complimentary"`. Bonificações integrais são agregadas em indicador exclusivo (`totalComplimentaryBonuses`). | **PASS** |
| **Validade e Consumo de Ciclos** | Risco de decrementar ciclos em reexecuções | Três tipos validados: `single_cycle`, `temporary` e `permanent`. Decremento ocorre apenas na emissão da competência no motor idempotente. Ao expirar, retorna deterministicamente ao preço base contratual. | **PASS** |

### 7.2. Evidências de Validação Automatizada
- **Testes de Domínio e Governança:** `EnterpriseSaaSDomainTests` (20/20 testes aprovados, cobrindo cálculo exato, consumo de ciclos temporários, expiração determinística, contabilidade de bonificação integral e rejeição de autoaprovação).
- **Teste Ponta a Ponta no PostgreSQL Limpo:** `CleanDatabaseHomologationE2ETests` (1/1 aprovado com aplicação de 109 migrations em `otica_homolog_e2e`).
- **Build de Produção do Frontend:** `npm run build` aprovado com 0 erros de compilação em todas as 58 rotas administrativas e operacionais.

---

## 8. PARECER FINAL: GO PARA O PRIMEIRO CLIENTE PILOTO

---

## 9. HOMOLOGAÇÃO DA PADRONIZAÇÃO DO FRONTEND ENTERPRISE E ACESSO ADMINISTRATIVO

### 9.1. Diagnóstico e Auditoria dos Componentes Legados
- **Identificação da Divergência:** A tela de cadastro público (`components/auth/AuthSplitCard.tsx` e `app/(auth)/signup/empresa/page.tsx`) ainda ofertava planos descontinuados (`START`, `PRO`, `PLUS`) com preços e regras desatualizadas.
- **Validação de Documento:** Ambos os formulários rejeitavam CNPJ com caracteres alfanuméricos (padrão RFB 2026), incompatível com o `BrazilianDocumentValidator` do backend.
- **Desafio de Segurança Administrativa:** A tela de login administrativo (`/admin-saas/login`) não possuía a transição para o desafio TOTP de 6 dígitos compulsório exigido pelo backend (`AdminAuthController`).
- **URL Administrativa Exigida:** Requisito de disponibilizar o acesso ao painel do CEO através da rota canônica `/adminhbvisionx/login`.

### 9.2. Correções Realizadas
1. **Padronização Global do Catálogo Comercial:**
   - [AuthSplitCard.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/components/auth/AuthSplitCard.tsx): `planCode` atualizado estritamente para `z.enum(["BASIC", "PRO"])`. Oferta atualizada para **Basic (R$ 299,00 / loja / mês)** e **Pro (R$ 499,00 / loja / mês - Recomendado)** com detalhamento das funcionalidades e revisão de contratação.
   - [app/(auth)/signup/empresa/page.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/(auth)/signup/empresa/page.tsx): `planOptions` e schema sincronizados com `BASIC` e `PRO`.
   - [pricingPlans.ts](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/plans/pricingPlans.ts), [types.ts](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/plans/types.ts), [PlanCard.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/plans/components/PlanCard.tsx), [PlanComparison.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/plans/components/PlanComparison.tsx) e [upgrade-plano/page.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/(app)/upgrade-plano/page.tsx): Catálogo do cliente atualizado com os dois planos canônicos, descrições oficiais e comparativo direto.
2. **Validador de CNPJ Alfanumérico (RFB 2026):**
   - Implementado nos componentes de cadastro algoritmo compatível com a Receita Federal (posições 1 a 12 com valores ASCII - 48, posições 13 e 14 dígitos verificadores módulo 11), permitindo CNPJs tradicionais e alfanuméricos válidos.
3. **Proteção Rigorosa no Backend (`AuthController.SignupV2`):**
   - [AuthController.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/AuthController.cs): Validação ativa que rejeita qualquer tentativa de contratação que não seja `BASIC` ou `PRO` com HTTP 400 `INVALID_PLAN`.
   - Validador de CNPJ no backend unificado com o `BrazilianDocumentValidator`.
4. **URL Administrativa Canônica e Desafio MFA TOTP:**
   - [next.config.mjs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/next.config.mjs): Adicionado rewrite transparente de `/adminhbvisionx/:path*` para `/admin-saas/:path*`.
   - [AdminSaasLayout](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/admin-saas/layout.tsx): Suporte à rota `/adminhbvisionx/login` e redirecionamento de logout.
   - [app/admin-saas/login/page.tsx](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/admin-saas/login/page.tsx): Fluxo em duas etapas com captura do código TOTP (6 dígitos) em caso de resposta `mfaRequired: true`, com interface intuitiva e retorno para credenciais.

### 9.3. Resultados das Validações Automatizadas
- **Suíte Backend Completa:** 795 testes aprovados (`OticaSaas.Api.Tests`), 0 falhas, 0 testes ignorados.
- **Compilação e Tipagem Frontend (Next.js):** `npm run build` aprovado com 0 erros de TypeScript e todas as 58 rotas estáticas e dinâmicas geradas com sucesso.
- **Integridade da Base:** `otica_dev` mantido 100% preservado.


