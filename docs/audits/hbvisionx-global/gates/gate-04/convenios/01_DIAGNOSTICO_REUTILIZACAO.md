# Diagnóstico e Reutilização — Convênios Comerciais (Gate Global 04-D)

## 1. Contexto e Objetivo
O objetivo do Gate Global 04-D é eliminar os dados mockados da rota comercial de Convênios (`/comercial/convenios`), integrando o cockpit de parcerias corporativas e convênios a entidades e serviços reais persistidos no PostgreSQL, preservando a governança de Cadastros e a integridade de cálculo do motor de Pricing.

---

## 2. Adendo Obrigatório: Contraprovas e Homologação Técnica do Gate 04-C (Metas Comerciais)
Em conformidade com as diretrizes de governança da Auditoria Sênior referente ao Parecer do Gate 04-C, são formalizados os seguintes esclarecimentos e contraprovas técnicas:

1. **Competência na Redução de Meta por Devolução:**
   - O `ProcessReturnCommandHandler` utiliza a competência da devolução (`ret.CreatedAt.ToString("yyyy-MM")`) ou a competência da venda original para ajustar o progresso da meta no período operacional corrente sem retroagir ou adulterar competências contábeis fechadas. O abatimento reflete o impacto financeiro líquido auditável.
2. **Garantia de Idempotência (`GOAL_RET_{ret.Id}`):**
   - O abatimento da meta por devolução possui chave de idempotência exclusiva baseada no GUID agregado da devolução processada (`GOAL_RET_{ret.Id}`), impedindo qualquer duplicidade em retentativas ou reprocessamento assíncrono.
3. **Isolamento de Vendedor e Filial:**
   - A dedução do progresso da meta é isolada rigorosamente pelo `SellerId` e escopo de filial (`BranchId`), assegurando que devoluções de um colaborador ou filial não contaminem as metas de terceiros.
4. **Matriz Reconciliada do Gate 04-C:**
   - 167 Integrados (Classe A) + 2 Mocks (Classe E) + 34 Indisponíveis/Fora de escopo (Classe F) = 203 itens exatos.

---

## 3. Diagnóstico de Reutilização em Convênios (Gate 04-D)

### 3.1 Entidades Existentes no Domínio e Persistência
- `CustomerAgreement` (`customer_agreements`):
  - Entidade mestre que define o convênio: `Name`, `Code`, `Description`, `DiscountType`, `DiscountValue`, `RequiresAuthorization`, `RequiresCardNumber`, `ValidityStart`, `ValidityEnd`, `MaxDiscountPercentage`, `Active`.
- `CustomerAgreementLink` (`customer_agreement_links`):
  - Vínculo direto de clientes/beneficiários ao convênio: `CustomerId`, `AgreementId`, `CardNumber`, `ValidUntil`, `IsPrimary`, `Active`.
- `AgreementDiscountTableLink` (`agreement_discount_table_links`):
  - Associação do convênio com tabelas de preço e desconto de catálogo (`DiscountResolverService`).
- `ConventionUsage` (`convention_usages`):
  - Histórico de aplicações do convênio em vendas com snapshot de desconto aplicado (`SaleId`, `DiscountApplied`, `EligibleAmount`, `SnapshotRulePercentage`).

### 3.2 Fronteira Arquitetural Estrita (Cadastros vs. Comercial)
- **`/cadastros/clientes/convenios` (Fonte da Verdade do Contrato):**
  - Mantém com exclusividade o formulário de cadastro, regras de negócio, limites de desconto, exigência de autorização e ciclo de vida do contrato.
- **`/comercial/convenios` (Cockpit Operacional Comercial):**
  - Painel de monitoramento da utilização de parcerias, consulta de beneficiários ativos, histórico de vendas concluídas com benefício, conferência de teto de margem com o Pricing e consulta de elegibilidade para Balcão/PDV.

### 3.3 Reutilização Arquitetural Efetivada
- Implementação integral de endpoints no controlador de domínio `CustomerAgreementsController` e `CustomerAgreementLinksController`.
- Criação de rota BFF proxy em `/api/comercial/convenios` e `/api/comercial/convenios/[id]/beneficiarios`.
- Reuso de `fetchBackendJson` com propagação de headers de autorização e tenant.

