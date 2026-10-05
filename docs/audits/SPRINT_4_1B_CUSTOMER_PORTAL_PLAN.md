# Plano de Evolução — Sprint 4.1B (Customer Portal Autenticado)

Este documento define o plano conceitual e de arquitetura para o Portal do Cliente Autenticado no ecossistema OticaSaas.

---

## 1. Escopo e Objetivos (Sprint 4.1B)

* **Objetivo Geral**: Implementar uma área restrita e segura de autoatendimento para o cliente final.
* **Bounded Context Separado**: Criar um fluxo de autenticação e controllers específicos de cliente, sem cruzar permissões ou logins com o backoffice administrativo do ERP.

---

## 2. Pilares Funcionais

1. **Cadastro e Login do Cliente**:
   * Conta criada a partir do e-mail do cadastro (`CustomerPortalAccount`).
   * Autenticação via JWT dedicada.
2. **Histórico e Document Center Restrito**:
   * Visualização de compras, receitas e ordens de serviço.
   * Download seguro e auditado de PDFs de receitas completas e comprovantes.
3. **Gestão de Garantias**:
   * Visualização de certificados de garantia ativos vinculados às compras (`WarrantyCertificate`).
4. **Hierarquia de Dependentes**:
   * Permite que um cliente responsável consulte o histórico e as OSs de seus dependentes (ex: filhos, cônjuge).
5. **Painel de Consentimento LGPD**:
   * Registro transparente de aceites e revogações de consentimentos (`marketing`, `whatsapp`, `email`, `sms`).

---

## 3. Diretrizes de Segurança

* **Tenant & Customer Isolation**: Cada consulta validará se o ID do cliente logado é o mesmo associado ao recurso ou a um de seus dependentes cadastrados, sob a regra:
  `jwt.CustomerId == recurso.CustomerId OR IsDependent(jwt.CustomerId, recurso.CustomerId)`
* **Sessão Segura**: Uso de RefreshToken específico de portal de cliente, com revogação em logout global.
