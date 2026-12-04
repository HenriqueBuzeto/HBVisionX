# Diagnóstico e Reutilização — Vales-Presente e Gift Cards (Gate Global 04-E)

## 1. Contexto e Objetivo
O **Gate Global 04-E** representa a eliminação definitiva do último mock operacional comercial do HBVisionX (`/comercial/vale-presente`). A missão consistiu em desvincular a tela dos dados estáticos em memória (`MOCK_GIFT_CARDS`), conectando-a ao motor de Gift Cards do backend, persistência transacional append-only no PostgreSQL, controle de concorrência atômico (OCC), rotas BFF Next.js seguras e integração bidirecional com Trocas e Devoluções (Gate 04-A).

---

## 2. Adendo Obrigatório: Contraprovas e Homologação Técnica do Gate 04-D (Convênios Comerciais)
Em estrito cumprimento aos apontamentos da Auditoria Sênior referente ao Parecer do Gate 04-D, foram implementadas as seguintes correções e contraprovas:

1. **Proteção e Mascaramento de Dados Pessoais de Beneficiários (P0):**
   - No endpoint `GET /api/customer-agreements/{agreementId}/beneficiaries`, foi adicionada segregação de escopo com verificação da permissão canônica `customers.sensitive_data.view`.
   - Usuários sem a chave `customers.sensitive_data.view` recebem o CPF do cliente e o número da carteirinha estritamente mascarados (`MaskDocument` e `MaskCardNumber`), exibindo apenas os 4 dígitos finais precedidos de asteriscos (`*******1234`), prevenindo exposição desnecessária em telas de consulta.
2. **Eliminação de Telemetria Enganosa no Pricing (P1):**
   - O campo `pricingIntegrationStatus` não é mais uma constante estática `"ACTIVE"`.
   - Agora é verificado dinamicamente no banco se existem vínculos de tabelas de desconto de convênio ativas via `AgreementDiscountTableLinks`. Caso positivo, retorna `"CONFIGURED"`; caso negativo, retorna `"NOT_CONFIGURED"`. Na interface, isso se reflete claramente como "CONFIGURADAS" ou "NÃO VINCULADAS".
3. **Reforço de Validação de Vigência Completa e Elegibilidade (P1):**
   - O endpoint `/api/commercial/agreements/eligibility` agora valida rigorosamente a janela temporal completa: início da vigência (`ValidityStart <= Hoje`), término (`ValidityEnd >= Hoje`), validade do vínculo do cliente (`ValidUntil >= Hoje`) e flags de ativação.
4. **Fronteira com Checkout PDV e Histórico de Vendas (P1):**
   - Formalizou-se que o endpoint de elegibilidade serve como validador de benefício em tempo de fechamento, enquanto os descontos concedidos são derivados dos lançamentos consolidados em `ConventionUsages` vinculados às vendas concretizadas.

---

## 3. Diagnóstico de Reutilização em Vales-Presente (Gate 04-E)

### 3.1 Ativos Preexistentes no Domínio
- **Entidades de Domínio:**
  - `GiftCard` (`backend/src/OticaSaas.Domain/Entities/GiftCard.cs`): com saldo original, saldo disponível, código seguro, código mascarado, escopo de resgate (`TENANT`/`BRANCH`), status (`ACTIVE`, `DEPLETED`, `EXPIRED`, `CANCELLED`) e controle de concorrência por `Version`.
  - `GiftCardTransaction` (`backend/src/OticaSaas.Domain/Entities/GiftCardTransaction.cs`): razão transacional de lançamentos (`ISSUE`, `REDEEM`, `REVERSAL`, `CANCEL`) com carimbo de data, saldo resultante e chave de idempotência.
- **Tabelas Persistidas no PostgreSQL:**
  - `gift_cards` e `gift_card_transactions`, migradas e ativas na base de dados.
- **Handlers de Comando MediatR:**
  - `IssueGiftCardCommandHandler.cs`: emissão de vale com geração de código alfanumérico seguro (CSPRNG via `RandomNumberGenerator`), criação atômica do cartão e da primeira movimentação de `ISSUE`, com proteção contra duplicidade por `IdempotencyKey`.
  - `RedeemGiftCardCommandHandler.cs`: resgate parcial ou total com validação de saldo, escopo de filial, status do cartão, bloqueio de saldo negativo, mutação da versão de concorrência (OCC) e captura de `DbUpdateConcurrencyException`.
  - `ReverseGiftCardCommandHandler.cs`: estorno atômico de resgates associados a uma venda cancelada ou devolvida, reutilizado diretamente pelo `ProcessReturnCommandHandler` do Gate 04-A com chave `GC_REV_{ret.Id}`.

### 3.2 Extensões Desenvolvidas para Fechamento Enterprise
- **Novo Comando de Cancelamento:**
  - `CancelGiftCardCommand` e `CancelGiftCardCommandHandler`: permite anular o saldo remanescente de um cartão de forma compensatória e auditada (`CANCEL`), preservando o histórico transacional.
- **Consultas Otimizadas:**
  - `GiftCardQueriesHandler.cs`: provê consultas agregadas para KPIs (`GetGiftCardsSummaryQuery`), extrato completo de movimentações (`GetGiftCardByIdQuery`) e conferência de saldo em tempo real (`CheckGiftCardBalanceQuery`).
- **Controlador API:**
  - `GiftCardsApi.cs` expandido com endpoints RESTful protegidos por `RequirePermission`.
- **Rotas BFF e Interface Next.js:**
  - Criação de endpoints em `app/api/comercial/vale-presente/` e redesenho operacional de `app/(app)/comercial/vale-presente/page.tsx` conectado aos dados reais.

