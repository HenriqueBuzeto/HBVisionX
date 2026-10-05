# Auditoria e Baseline Visual Inicial - UI/UX Premium

Este documento serve como a linha de base (baseline) inicial para mensurar a evolução e o impacto da padronização visual premium.

---

## 1. Inventário Quantitativo Inicial

| Métrica | Valor Inicial |
| :--- | :--- |
| **Total de Páginas Auditadas** | ~35 rotas/páginas |
| **Total de Componentes de UI/Recursos** | ~80 componentes |
| **Total de Cards Encontrados** | ~60 cards |
| **Total de Tabelas Encontradas** | ~15 tabelas |

---

## 2. Ocorrências de Padrões Antigos / Translúcidos

| Padrão / Classe Antiga | Ocorrências Identificadas |
| :--- | :--- |
| `bg-white/70` | 20 arquivos |
| `bg-white/80` | 4 arquivos |
| `bg-white/90` | 3 arquivos |
| `backdrop-blur` (para contêineres/cards) | 38 arquivos |
| `dark:bg-white/[0.02]` | 12 arquivos |
| `shadow-sm` (em cards principais) | ~40 ocorrências |

---

## 3. Componentes Fora do Padrão Prioritários

1. **`CustomersSummaryCards.tsx`**: Conflito entre pseudo-elementos `::before` definidos no CSS global e no Tailwind inline (`before:absolute before:left-0`).
2. **`KpiCard.tsx`**: Fundo translúcido (`bg-white/70` e `dark:bg-neutral-900/60`) que causa perda de contraste no modo claro sobre o fundo quadriculado.
3. **`CustomersTable.tsx` & `RegistryListTable.tsx`**: Uso de fundos translúcidos (`dark:bg-white/[0.02]`) nas tabelas, reduzindo legibilidade em modo escuro.
4. **`app/(app)/relatorios/comercial/page.tsx`**: Contêiner de filtros (`bg-card/80 dark:bg-card/40`) e cards de KPI com baixo contraste e sem faixas de destaque superior.

---

## 4. Próxima Etapa
- Atualizar a folha de estilos global `globals.css` para introduzir as classes premium do Design System.
