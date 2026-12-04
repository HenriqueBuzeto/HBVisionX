# GATE GLOBAL 03 — INCONSISTÊNCIAS COMPROVADAS E CLASSIFICAÇÃO

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  

---

## 1. Classificação das Inconsistências Auditadas

Ao cruzar os 196 itens ativos do HBVisionX com a execução real dos controllers e rotas BFF, as inconsistências foram segregadas entre:
- **Divergências Documentais (Audit Findings Resolvidos):** Casos em que a tela possui integração real e completa, mas havia sido registrada apenas pela chamada secundária de filiais (`/api/branches`).
- **Defeitos Reais de Código / Contrato:** Ocorrências que demandaram correções cirúrgicas no Gate 03.
- **Pendências Mapeadas para Próximos Gates:** Telas simuladas no Comercial mantidas propositalmente para o Gate 04.

---

## 2. Inconsistências Reais Comprovadas e Status

| Código | Localização | Diagnóstico Técnico | Severidade | Ação Realizada no Gate 03 |
|---|---|---|---|---|
| **INC-03-01** | `app/(app)/financeiro/dre/page.tsx` | Desestruturação de `isTenantDirector` no frontend mesmo após migração para `PermissionKey`. | Média | **CORRIGIDO:** Removido `isTenantDirector`. Consolidação estritamente controlada por `financeiro.dre.visualizar_todas_filiais`. |
| **INC-03-02** | `components/layout/Sidebar.tsx` (`fiscal-xml-recebidos`) | Rota de XML recebidos apontava para central que apenas filtra modelos 55/65 emitidos. Backend não possui DF-e de terceiros. | Alta | **CORRIGIDO:** Reclassificado como `comingSoon: true` com justificativa clara sobre manifestação do destinatário. |
| **INC-03-03** | `components/layout/Sidebar.tsx` (`ordens-pedidos-lab`) | Apontava para tela de laboratórios externos (`/laboratorio/laboratorios-externos`), que é apenas lista mockada de remessas e não emissor de pedidos. | Alta | **CORRIGIDO:** Reclassificado como `comingSoon: true`, evitando oferta de função divergente da prometida. |
| **INC-03-04** | `components/layout/Sidebar.tsx` (`fiscal-nfce` e `fiscal-nfe`) | Itens de menu davam a entender emissão direta de documentos, mas direcionavam para configuradores de ambiente e série em `/settings/fiscal/*`. | Média | **CORRIGIDO:** Rótulos ajustados no menu para "Configuração NFC-e" e "Configuração NF-e". |
| **INC-03-05** | Comercial (5 páginas: Trocas, Comissões, Metas, Convênios, Vale-Presente) | Interfaces operam exclusivamente com mocks locais em memória. | Alta | **MAPEADO:** Registrado como Classe E na matriz; execução mantida para o **Gate Global 04**. |

