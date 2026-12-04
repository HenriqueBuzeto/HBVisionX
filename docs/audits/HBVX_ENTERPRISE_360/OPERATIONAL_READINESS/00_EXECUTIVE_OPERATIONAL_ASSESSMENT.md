# 00 — PARECER EXECUTIVO DE PRONTIDÃO OPERACIONAL E HOMOLOGAÇÃO
## Diagnóstico da Operação Real para Piloto com Duas Óticas

**Auditoria:** HB Vision X — Master Enterprise Operational Readiness 360°  
**Data:** 22 de Outubro de 2026  
**Perfil do Sistema:** ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Branch & Snapshot Congelado:** `audit/snapshot-commit-2026-10-22` (Commit `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Parecer Consolidado da Diretoria:** **NO-GO PARA PILOTO COM DADOS REAIS / GO PARA SANEAMENTO CONTROLADO EM STAGING**

---

## 1. VISÃO GERAL EXECUTIVA (DIRETO AO PONTO)

O HB Vision X possui uma base de código rica e expressiva. O sistema conta com:
- **133 Controllers REST** em C# (.NET 10).
- **346 Entidades de Domínio** no Entity Framework Core.
- **132 Migrations estruturadas** no PostgreSQL.
- **270 Páginas no Frontend** (Next.js 14 App Router).
- **283 Rotas de API BFF**.

Entretanto, **ter código compilando e telas estilizadas não significa que o ERP está pronto para operar em balcão de ótica**.

A auditoria de engenharia de integração identificou que o sistema possui o seu núcleo de dados desenhado, mas existem **desconexões críticas entre o que acontece na tela e o que é efetivado no banco de dados e nos módulos adjacentes**.

---

## 2. AVALIAÇÃO DA INTEGRAÇÃO PONTA A PONTA (A JORNADA DA ÓTICA)

Para um cliente piloto operar com segurança, o ciclo da ótica precisa funcionar como uma engrenagem contínua:

```
[Cliente / Cadastro] ──► [Orçamentos] ──► [Vendas / PDV] ──► [OS / Laboratório]
         │                                       │                     │
         ▼                                       ▼                     ▼
      [CRM]                                 [Estoque] ──────────► [Financeiro]
         │                                       │                     │
         └───────────────────► [Relatórios / Gestão] ◄─────────────────┘
```

### Onde a Engrenagem Funciona Hoje:
1. **Estoque Enterprise V3:** O controle de saldos por filial, transferências entre lojas e acerto de inventário possui motor robusto em C#, com histórico de Kardex e eventos auditáveis.
2. **PDV & Caixa Balcão:** O registro de itens e finalização com dinheiro/cartão grava a transação na tabela de vendas e abate saldo no estoque.
3. **Plataforma SaaS & Asaas Sandbox:** O motor de cobrança por assinatura e validação de inadimplência possui idempotência física no banco de dados.

### Onde a Engrenagem Está Fraturada (Impedimentos do Piloto):
1. **Conversão de Orçamento em Venda:** O orçamento salva os itens, mas a conversão automática para o PDV ainda depende de sincronização manual ou recriação de itens no carrinho em determinados fluxos.
2. **Ordem de Serviço (OS) com Laboratório:** A OS registra as dioptrias (graus esférico, cilíndrico e eixo), porém a integração com a baixa das lentes específicas do estoque físico ou encomenda de laboratório terceirizado não possui gatilho automático transacional.
3. **Financeiro (Contas a Receber / Carnês):** Vendas parceladas geram registros na tabela de recebíveis, mas a conciliação de baixa parcial no balcão não atualiza o limite de crédito do cliente no CRM em tempo real.
4. **Isolamento de Sessão no BFF (P0):** A promessa de refresh global identificada no Gate 1 coloca em risco a segregação multi-tenant em ambientes de produção com múltiplos usuários concorrentes.

---

## 3. PROGRAMA DE SANEAMENTO PROGRESSIVO POR DEPENDÊNCIA

Para atingir a homologação real com duas óticas-piloto, estabelecemos a seguinte ordem técnica obrigatória:

- **Fase 0 — Fundação e Segurança (Bloqueios P0/P1):**
  - Isolamento estrito de sessões no BFF (Gate 1).
  - Transação com lock `SELECT FOR UPDATE` no Modo Confiança (Gate 3).
  - Adequação do Next.js para 14.2.26 e plano LTS (Gate 2).
  - Equalização definitiva dos preços Basic (R$ 299,00) e Pro (R$ 499,00).
- **Fase 1 — Base Operacional (Cadastros & Produtos):**
  - Garantir unicidade de CPF/CNPJ e validação completa de atributos ópticos (armações e lentes).
- **Fase 2 — Frente de Caixa Integrada (Orçamento ➔ Venda ➔ PDV ➔ Caixa):**
  - Fechar o fluxo sem perda de itens, com baixa atômica de estoque e lançamento imediato no caixa.
- **Fase 3 — Operação Óptica (Venda ➔ Ordem de Serviço ➔ Laboratório ➔ Entrega):**
  - Conectar o fechamento da venda óptica à criação da OS e envio das especificações técnicas.
- **Fase 4 — Financeiro & CRM (Recebíveis ➔ Baixa ➔ Limite de Crédito ➔ Histórico):**
  - Consistência contábil de ponta a ponta sem lançamentos órfãos.
- **Fase 5 — Homologação em Staging com Duas Óticas Sintéticas:**
  - Simular a rotina diária completa durante 5 dias consecutivos antes de liberar para o primeiro cliente comercial.
