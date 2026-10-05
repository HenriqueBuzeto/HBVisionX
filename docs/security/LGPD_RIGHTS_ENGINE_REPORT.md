# Relatório do Motor de Direitos LGPD (LGPD Rights Engine Report)

Este relatório detalha a implementação técnica do Motor de Direitos do Titular (LGPD Rights Engine) realizada na **Sprint 4 — LGPD Rights Engine** do ERP ÓticasSaaS.

---

## 1. Endpoints Criados e Permissões

Todos os endpoints exigem autenticação ativa, isolamento rígido de tenant (Tenant Isolation) e validação de permissões corporativas específicas:

| Método | Endpoint | Permissões Exigidas | Função |
| :--- | :--- | :--- | :--- |
| **GET** | `/api/lgpd/export/{customerId}` | `lgpd.export`, `customers.sensitive.export` | Exporta os dados pessoais, vendas, financeiro e consentimentos em um arquivo ZIP contendo JSON e PDF. |
| **POST** | `/api/lgpd/anonymize/{customerId}` | `lgpd.anonymize` | Substitui os dados de identificação pessoal por termos genéricos, preservando a integridade das transações. |
| **GET** | `/api/lgpd/can-forget/{customerId}` | `lgpd.forget` | Pre-valida se o cliente pode ser excluído fisicamente ou se há bloqueios legais. |
| **DELETE** | `/api/lgpd/forget/{customerId}` | `lgpd.forget` | Exclui fisicamente o registro do cliente, caso passe nas validações legais de retenção. |

---

## 2. Regras de Retenção e Travas de Segurança (Pre-Validation)

Para garantir a segurança jurídica do ERP SaaS e de seus inquilinos, a exclusão física (`DELETE /api/lgpd/forget`) é bloqueada se o titular possuir vínculos ativos que exijam guarda legal (ex: Código Tributário Nacional e Código Civil):

* **Histórico de Vendas Recentes**: Bloqueia se houver vendas nos últimos **5 anos** (prazo de guarda para fiscalização tributária).
* **Títulos Financeiros em Aberto**: Bloqueia se existirem títulos a receber com status diferente de `"paid"`.
* **Documentos Fiscais Vinculados**: Bloqueia se existirem notas fiscais eletrônicas (`FiscalDocument`) emitidas no CPF do titular.

> [!WARNING]
> Caso a exclusão física seja bloqueada, o endpoint responde com status `400 Bad Request` indicando os motivos do bloqueio e sugerindo a **anonimização** como alternativa segura.

---

## 3. Regra de Anonimização (Fluxo Padrão)

A anonimização preserva a integridade financeira e contábil do sistema sem violar a privacidade. Os dados são convertidos nos seguintes valores:
* **Nome**: `Cliente Anonimizado LGPD`
* **CPF / Telefone**: `null` (e hashes de busca correspondentes limpos)
* **E-mail**: `anon-{customerId}@lgpd.local` (e hashes limpos)
* **Notes**: `Dados anonimizados por solicitação LGPD`
* **Tags**: Removidas completamente.
* **Metadata de Auditoria**: O registro é marcado com `IsAnonymized = true`, `AnonymizedAt = DateTimeOffset.UtcNow` e `AnonymizedBy = actorUserId`.

---

## 4. Auditoria e Rastreabilidade

Todas as operações de direitos da LGPD gravam eventos de auditoria imutáveis na tabela `AuditEvents` por meio da classe `AuditWriter`, registrando:
* `Action`: ex. `lgpd.export.success`, `lgpd.anonymize.success`, `lgpd.forget.rejected`.
* `ActorUserId`: ID do usuário administrador que efetuou a operação.
* `CorrelationId`: Rastreamento de transações ponta a ponta na API.
* `Metadata`: Dados da operação (sem vazar CPF, e-mail ou telefone reais do titular).

---

## Status Final da Sprint 4

* **Status**: **CONCLUÍDO ✅**
* **Mapeamento de banco de dados**: Migration criada.
* **Testes runtime**: Validador estático e lógico aprovado com sucesso.
