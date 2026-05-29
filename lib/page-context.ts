/**
 * Mapeamento path → título contextual e subtítulo
 * Evita repetição da marca na navbar; foca no contexto da página
 */

export type PageContext = {
  title: string;
  subtitle: string;
};

const PAGE_CONTEXT: Record<string, PageContext> = {
  "/dashboard": {
    title: "Visão estratégica",
    subtitle: "Indicadores principais, vendas e desempenho em tempo real",
  },
  "/dashboard/indicadores": {
    title: "Indicadores",
    subtitle: "Métricas e KPIs da operação",
  },
  "/dashboard/agenda": {
    title: "Agenda do dia",
    subtitle: "Compromissos e tarefas programadas",
  },
  "/dashboard/pedidos-pendentes": {
    title: "Pedidos pendentes",
    subtitle: "Acompanhamento de pedidos em aberto",
  },
  "/dashboard/alertas": {
    title: "Alertas",
    subtitle: "Pendências e notificações prioritárias",
  },
  "/dashboard/resumo-financeiro": {
    title: "Resumo financeiro",
    subtitle: "Fluxo de caixa, contas e DRE",
  },
  "/cadastros/clientes": {
    title: "Clientes",
    subtitle: "Gestão da base de clientes, histórico e relacionamento",
  },
  "/cadastros/produtos": {
    title: "Produtos",
    subtitle: "Catálogo e estoque de produtos",
  },
  "/comercial/orcamentos": {
    title: "Orçamentos",
    subtitle: "Propostas e orçamentos em andamento",
  },
  "/comercial/pedidos": {
    title: "Pedidos",
    subtitle: "Gestão de pedidos de venda",
  },
  "/comercial/vendas": {
    title: "Vendas",
    subtitle: "Histórico e lançamento de vendas",
  },
  "/comercial/pdv": {
    title: "PDV",
    subtitle: "Ponto de venda integrado",
  },
  "/optica/receitas": {
    title: "Receitas oftalmológicas",
    subtitle: "Receituário e prescrições",
  },
  "/financeiro/caixa": {
    title: "Caixa",
    subtitle: "Abertura, fechamento e movimentações",
  },
  "/financeiro/contas-receber": {
    title: "Contas a receber",
    subtitle: "Títulos e cobranças",
  },
  "/financeiro/contas-pagar": {
    title: "Contas a pagar",
    subtitle: "Obrigações e pagamentos",
  },
  "/estoque/geral": {
    title: "Estoque geral",
    subtitle: "Posição e movimentações",
  },
  "/relatorios/comercial": {
    title: "Relatórios comerciais",
    subtitle: "Vendas, desempenho e metas",
  },
  "/administracao/configuracoes": {
    title: "Configurações",
    subtitle: "Parâmetros gerais do sistema",
  },
};

const DEFAULTS: Record<string, PageContext> = {
  "/cadastros": { title: "Cadastros", subtitle: "Pessoas, produtos e estrutura" },
  "/comercial": { title: "Comercial", subtitle: "Vendas, orçamentos e PDV" },
  "/optica": { title: "Óptica", subtitle: "Receitas, lentes e adaptação" },
  "/ordens-laboratorio": { title: "Ordens e Laboratório", subtitle: "OS e produção" },
  "/estoque": { title: "Estoque", subtitle: "Inventário e movimentações" },
  "/compras": { title: "Compras", subtitle: "Pedidos e entrada de mercadorias" },
  "/financeiro": { title: "Financeiro", subtitle: "Caixa, contas e DRE" },
  "/fiscal": { title: "Fiscal", subtitle: "Notas fiscais e conformidade" },
  "/crm": { title: "CRM / Pós-venda", subtitle: "Relacionamento e retenção" },
  "/relatorios": { title: "Relatórios", subtitle: "Análises e indicadores" },
  "/ecommerce": { title: "E-commerce", subtitle: "Loja online e sincronização" },
  "/administracao": { title: "Administração", subtitle: "Perfis, logs e integrações" },
  "/ajuda": { title: "Ajuda", subtitle: "Suporte e documentação" },
};

export function getPageContext(pathname: string): PageContext {
  const path = pathname || "/";
  if (path === "/" || path === "/dashboard") return PAGE_CONTEXT["/dashboard"] ?? { title: "Visão estratégica", subtitle: "Indicadores e operação em tempo real" };
  if (PAGE_CONTEXT[path]) return PAGE_CONTEXT[path];

  const segment = "/" + (path.split("/").filter(Boolean)[0] ?? "");
  if (DEFAULTS[segment]) return DEFAULTS[segment];

  const parts = path.split("/").filter(Boolean);
  const last = parts[parts.length - 1] ?? "";
  const label = last
    .split("-")
    .map((w) => w.charAt(0).toUpperCase() + w.slice(1))
    .join(" ");

  return {
    title: label || "Início",
    subtitle: "Acompanhamento da operação",
  };
}

export function getFormattedDate(): string {
  return new Date().toLocaleDateString("pt-BR", {
    weekday: "short",
    day: "numeric",
    month: "short",
  });
}
