# Plano de Evolução — Sprint 4.1A (Customer Experience - Rastreamento Público)

Este documento define o plano conceitual e de arquitetura para a área pública de rastreamento de Ordens de Serviço (OS) no ecossistema OticaSaas.

---

## 1. Escopo e Objetivos (Sprint 4.1A)

* **Objetivo Geral**: Permitir o acompanhamento público e anônimo de ordens de serviço e o acesso a documentos básicos de forma mobile-first, sem a necessidade de autenticação/login do cliente final.
* **Divisão de Fases**:
  * **Sprint 4.1A**: Rastreamento público sem login, timeline amigável, documentos públicos básicos e auditoria.
  * **Sprint 4.1B (Futuro)**: Portal autenticado completo com login do cliente, histórico de compras e receitas detalhadas.

---

## 2. Casos de Uso do Portal Público (Sprint 4.1A)

1. **Rastreamento Sem Autenticação**:
   * O cliente final acessa um link público e seguro contendo um token único legível e amigável (`TrackingCode`), em vez de expor o GUID interno da OS.
   * Exemplo de URL: `https://portal.oticasaas.com/tracking/OR-2026-8F3K-92LA`
   * Retorna os dados resumidos da OS, a timeline amigável e informações básicas da filial (sem expor `TenantId`, `BranchId`, etc.).
2. **Visualização de Timeline Amigável**:
   * O portal não exibe termos técnicos de produção. O `CustomerTimelineService` converte os estados em mensagens acolhedoras e compreensíveis para o cliente.
3. **Document Center Público**:
   * O cliente pode baixar apenas documentos públicos permitidos: comprovante de entrega, termos de garantia e resumo da OS (receitas completas e históricos de compras exigem login e ficam para a 4.1B).
   * Cada download ou visualização pública gera um log na tabela de auditoria (`AuditEvent`) com a ação correspondente.

---

## 3. Segurança, Isolamento e Proteção Anti-Abuso

* **Bloqueio de IDs e Dados Sensíveis**: As rotas públicas nunca retornam IDs de banco, `TenantId`, `BranchId` ou dados financeiros detalhados.
* **Proteção Anti-Abuso**:
  * Endpoint público de rastreamento possui controle de taxa (rate limiting).
  * Retornos de buscas por tokens inválidos são genéricos (`404 NotFound`), sem informar se o tenant existe.
  * Mascaramento do nome do cliente (ex. "Henrique B.").
