# GATE GLOBAL 02 — TRATATIVA DE DUPLICIDADES, ALIASES E ROTAS LEGADAS

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  

---

## 1. Mapeamento de Atalhos e Aliases Canônicos (Classe C)

No HBVisionX, certos itens de menu apontam intencionalmente para rotas compartilhadas por razões de ergonomia operacional do lojista (atalhos de trabalho) ou porque uma página mestra agrega múltiplas visões através de abas ou painéis unificados.

### 1.1. Atalhos de Acesso Operacional

| ID Item | Módulo de Origem | Rótulo no Menu | Rota Apontada | Rota Canônica Original | Justificativa Arquitetural |
|---|---|---|---|---|---|
| HBVX-AUD-034 | Cadastros > Produtos | Tabela de desconto | `/cadastros/clientes/tabelas-desconto` | `/cadastros/clientes/tabelas-desconto` | Atalho ergonômico no submenu de Produtos para configurar regras comerciais compartilhadas com clientes. |
| HBVX-AUD-043 | Comercial | Gestão de Caixa | `/financeiro/caixa` | `/financeiro/caixa` | Atalho no Comercial para que gerentes e vendedores acessem o fechamento de caixa sem trocar de módulo. |

### 1.2. Telas Mestras com Visões Agregadas / Abas (Relatórios)

O módulo de Relatórios utiliza 6 páginas mestras consolidadas que respondem por 28 itens de menu através de abas de navegação interna (`tab=...` ou `aba=...`) ou visualizações agregadas:

1. **`/relatorios/bi` (3 itens):**
   - Visão Executiva & BI (`/relatorios/bi`)
   - Comparativo de Filiais (`/relatorios/bi?tab=filiais`)
   - Metas & Performance (`/relatorios/bi?tab=metas`)
2. **`/relatorios/comercial` (6 itens):**
   - Vendas Consolidadas (`/relatorios/comercial`)
   - Análise por Produto, Marcas, Orçamentos, Balcão/Cupons e Comissões (todos consolidados na página analítica de vendas).
3. **`/relatorios/clientes` (4 itens):**
   - Base de Clientes & RFM (`/relatorios/clientes`)
   - CLV & Cohorts, Inativos e Parcerias (consolidados na página analítica de clientes).
4. **`/relatorios/estoque` (5 itens):**
   - Posição & Disponibilidade (`/relatorios/estoque`)
   - Giro ABC, Kardex, Compras e Inventário (consolidados na visão analítica de estoque).
5. **`/relatorios/laboratorio` (4 itens):**
   - Painel de OS (`/relatorios/laboratorio`)
   - SLA (`?tab=sla`), Retrabalho (`?tab=retrabalho`), Mix Óptico (`?tab=mix-optico`).
6. **`/relatorios/financeiro` (6 itens):**
   - Painel Geral (`/relatorios/financeiro`)
   - Contas a Receber, Contas a Pagar, Fluxo de Caixa, DRE Gerencial, Conciliação (consolidados na central financeira de relatórios).
7. **`/relatorios/governanca` (6 itens):**
   - Abas por parâmetro `?tab=auditoria`, `?tab=permissoes`, `?tab=catalogo`, `?tab=dados`, `?tab=integridade`, `?tab=excecoes`.

---

## 2. Diagnóstico de Rotas Legadas Órfãs

A auditoria identificou a existência de rotas legadas residuais no sistema de arquivos:
- `app/(app)/ordens-servico/page.tsx`:
  - **Diagnóstico:** Página protótipo legada com dados estáticos `mockServiceOrders: []`.
  - **Ação no Gate 02:** O Sidebar foi canonicamente apontado para `app/(app)/comercial/ordens-servico/page.tsx`, que é a página oficial, completa e integrada ao backend.
  - **Recomendação para Próximos Gates:** Manter a rota física `/ordens-servico` como redirecionamento 301/rewrite para `/comercial/ordens-servico` no `next.config.mjs` para evitar links quebrados em favoritos de usuários.
- Páginas de Administração vs Configurações:
  - Rotas de auditoria, integrações e usuários existem tanto em `/administracao/*` quanto em `/settings/*`. O Gate 02 manteve ambos os itens apontando para suas rotas correspondentes ativas, preservando a segregação entre administração técnica corporativa e parametrização de franquias.

