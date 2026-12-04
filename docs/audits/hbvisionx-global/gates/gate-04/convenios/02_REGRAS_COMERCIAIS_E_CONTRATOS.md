# Regras Comerciais e Contratos — Convênios Comerciais (Gate Global 04-D)

## 1. Regras de Negócio de Convênios Corporativos

### 1.1 Vigência e Status de Convênios
Um convênio pode assumir três estados no ciclo comercial:
1. **ACTIVE (Vigente):** Ativo (`Active == true`) e dentro do período de vigência (`ValidityEnd == null || ValidityEnd >= Hoje`).
2. **EXPIRED (Expirado):** Ativo no cadastro, porém com data de término inferior ao dia de operação (`ValidityEnd < Hoje`).
3. **INACTIVE (Inativo):** Desativado operacionalmente pelo cadastro (`Active == false`).

### 1.2 Regras de Desconto Comercial e Margem
- **Tipo de Desconto (`DiscountType`):**
  - `percentage`: Desconto percentual aplicado sobre os itens elegíveis da venda.
  - `fixed_value`: Desconto em valor monetário fixo.
  - `price_table`: Desconto parametrizado por tabela específica ligada via `AgreementDiscountTableLink`.
- **Teto Máximo (`MaxDiscountPercentage`):**
  - Limite superior de corte parametrizado para impedir erosão de margem do lojista.
- **Interação com o Motor de Pricing (`DiscountResolverService`):**
  - O convênio possui prioridade 2 (abaixo apenas de desconto nominal individual do cliente, e com precedência sobre tabelas genéricas de grupos de clientes e promoções sazonais).

### 1.3 Validação de Beneficiários e Vínculos
- O cliente/beneficiário é vinculado via `CustomerAgreementLink`.
- Cada cliente pode ter múltiplos convênios, mas apenas um pode ser assinalado como **Principal (`IsPrimary`)**.
- A elegibilidade no PDV/Balcão valida simultaneamente:
  - Vínculo ativo (`CustomerAgreementLink.Active == true`).
  - Validade do vínculo (`CustomerAgreementLink.ValidUntil == null || ValidUntil >= Hoje`).
  - Convênio ativo e vigente (`CustomerAgreement.Active && ValidityEnd >= Hoje`).

---

## 2. Contratos de API Implementados

### 2.1 Backend API (ASP.NET Core / C#)
1. `GET /api/commercial/agreements/summary`
   - Retorna: `CommercialAgreementsSummaryDto` contendo:
     - `totalAgreements`: int
     - `activeAgreementsCount`: int
     - `totalBeneficiaries`: int
     - `totalDiscountGrantedAmount`: decimal
     - `totalSalesUtilized`: int
     - `pricingIntegrationStatus`: "ACTIVE"
     - `items`: Lista de `CommercialAgreementItemDto`
2. `GET /api/customer-agreements/{id}/beneficiaries`
   - Retorna: Lista de beneficiários vinculados (`AgreementBeneficiaryItemDto`) com nome, documento, carteirinha e status.
3. `GET /api/commercial/agreements/eligibility?customerId={guid}`
   - Retorna: `CustomerEligibilityResponseDto` indicando elegibilidade do cliente e lista de convênios válidos aplicáveis na venda.

### 2.2 BFF Next.js Routes
1. `GET /api/comercial/convenios` -> Proxy seguro para `/api/commercial/agreements/summary`.
2. `GET /api/comercial/convenios/[id]/beneficiarios` -> Proxy seguro para `/api/customer-agreements/{id}/beneficiaries`.

