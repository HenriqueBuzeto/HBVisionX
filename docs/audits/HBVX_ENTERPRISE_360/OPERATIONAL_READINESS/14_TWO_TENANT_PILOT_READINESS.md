# 14 — PREPARAÇÃO E PROTOCOLO DO PILOTO COM DUAS ÓTICAS

Para validar o ERP HB Vision X antes de qualquer lançamento aberto ao público, a Diretoria estabeleceu a realização de um **Piloto Supervisionado com 2 Óticas Independentes**.

---

## 1. PERFIS E TOPOLOGIA DOS PILOTOS

```
┌──────────────────────────────────────┐       ┌──────────────────────────────────────┐
│           ÓTICA PILOTO A             │       │           ÓTICA PILOTO B             │
│      (Operação Single-Store)         │       │     (Operação Multi-Store Rede)      │
│  - 1 Loja Física / Balcão Único     │       │  - Matriz Centro + Filial Shopping   │
│  - Foco: Agilidade no PDV & OS       │       │  - Foco: Transferências & Kardex     │
│  - Crediário Próprio & Caixa         │       │  - Relatório Consolidado / DRE       │
└──────────────────┬───────────────────┘       └──────────────────┬───────────────────┘
                   │                                              │
                   ▼                                              ▼
          Tenant A (Isolado)                             Tenant B (Isolado)
                   │                                              │
                   └──────────────────────┬───────────────────────┘
                                          ▼
                            [Banco PostgreSQL Compartilhado]
                             (Isolamento Estrito por Tenant)
```

---

## 2. CRITÉRIOS DE ACEITE OBRIGATÓRIOS ANTES DE INSERIR DADOS REAIS

1. **Zero Vazamento Multi-Tenant:** Comprovado que o operador da Ótica A não consegue buscar clientes, produtos ou faturas da Ótica B, mesmo manipulando IDs na URL ou requisições HTTP.
2. **Caixa sem Divergência de Centavos:** Fechamento cego de caixa batendo 100% com o total de recebimentos em dinheiro, cartão e Pix.
3. **Rastreabilidade de Estoque:** Nenhuma saída ou entrada de armação/lente sem o respectivo registro no Kardex com ID do operador responsável.
4. **Resiliência a Queda de Conexão:** Nenhuma venda corrompida ou duplicada em caso de oscilação momentânea de internet durante a finalização do pedido.
5. **Simulado de Recuperação de Desastre (Disaster Recovery):** Execução comprovada de restauração de backup com RTO inferior a 20 minutos.
