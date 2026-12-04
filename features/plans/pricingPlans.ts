import type { Plan, PlanFAQItem, PlanFeatureGroup, PlanQuickMatrixRow } from "@/features/plans/types";

export const pricingPlans: Plan[] = [
  {
    id: "basic",
    name: "Basic",
    priceCents: 29900,
    priceLabel: "R$ 299,00",
    slogan: "Operação essencial completa e profissional para sua ótica",
    description:
      "Fluxo comercial completo: frente de caixa, ordens de serviço, receitas oftalmológicas, estoque, faturamento e gestão diária confiável.",
    targetProfile:
      "Óticas independentes e operações que buscam um sistema robusto, rápido e com conformidade total para o dia a dia.",
    highlights: [
      "PDV rápido e controle de caixa",
      "Ordens de serviço e prescrições",
      "Estoque, produtos e compras essencial",
      "Suporte padrão especializado"
    ],
    benefits: [
      "Frente de caixa (PDV) de alta performance",
      "Ordens de serviço (OS) completas para laboratório",
      "Receitas oftalmológicas e histórico clínico do cliente",
      "Cadastro completo de clientes, produtos, médicos e fornecedores",
      "Controle de estoque físico e financeiro",
      "Financeiro operacional: contas a pagar, receber e conciliação",
      "Relatórios operacionais essenciais",
      "Emissão de vendas, carnês e comprovantes",
      "Multi-usuário com permissões por perfil",
      "Segurança e backup diário automático"
    ],
    limitations: [
      "Sem DRE Gerencial consolidado e visão avançada de margens",
      "Sem CRM com inteligência artificial e insights automáticos",
      "Sem gestão avançada de metas e comissionamento",
      "Suporte padrão (dias úteis em horário comercial)"
    ],
    cta: {
      label: "Contratar Plano Basic",
      href: "/signup?plano=basic"
    }
  },
  {
    id: "pro",
    name: "Pro",
    priceCents: 49900,
    priceLabel: "R$ 499,00",
    slogan: "Gestão inteligente, inteligência de negócios e escala comercial",
    description:
      "Toda a base operacional do Basic mais inteligência analítica, DRE Gerencial, CRM com IA, metas de vendas e comissionamento.",
    badge: "Recomendado",
    targetProfile:
      "Óticas em expansão, redes e gestores que exigem controle analítico de lucratividade e ferramentas avançadas de vendas.",
    highlights: [
      "Tudo do plano Basic incluído",
      "DRE Gerencial e análise de lucratividade",
      "CRM com IA e insights de recompra",
      "Gestão de metas e comissões da equipe",
      "Suporte prioritário"
    ],
    benefits: [
      "Todas as funcionalidades do plano Basic",
      "DRE Gerencial completo com visão por competência e caixa",
      "Análise de lucratividade por produto, marca e categoria",
      "CRM com inteligência artificial para previsão de recompra e pós-venda",
      "Gestão estruturada de metas individuais e coletivas de vendedores",
      "Cálculo flexível de comissionamento automático",
      "Relatórios executivos e dashboards de performance em tempo real",
      "Suporte técnico prioritário com fila acelerada",
      "Evolução contínua e recursos inteligentes para crescimento de vendas"
    ],
    limitations: [],
    cta: {
      label: "Contratar Plano Pro",
      href: "/signup?plano=pro"
    }
  }
];

export const planQuickMatrix: PlanQuickMatrixRow[] = [
  {
    id: "pdv_os",
    label: "PDV, Vendas e Ordens de Serviço (OS)",
    values: [
      { planId: "basic", included: true },
      { planId: "pro", included: true }
    ]
  },
  {
    id: "estoque_financeiro",
    label: "Estoque, Compras e Financeiro Operacional",
    values: [
      { planId: "basic", included: true },
      { planId: "pro", included: true }
    ]
  },
  {
    id: "prescricoes_clinica",
    label: "Prescrições Oftalmológicas e Histórico Clínico",
    values: [
      { planId: "basic", included: true },
      { planId: "pro", included: true }
    ]
  },
  {
    id: "dre_gerencial",
    label: "DRE Gerencial e Análise de Margens",
    values: [
      { planId: "basic", included: false, note: "Exclusivo Pro" },
      { planId: "pro", included: true, note: "Completo" }
    ]
  },
  {
    id: "crm_ia",
    label: "CRM com IA e Insights de Recompra",
    values: [
      { planId: "basic", included: false, note: "Exclusivo Pro" },
      { planId: "pro", included: true, note: "Inteligente" }
    ]
  },
  {
    id: "metas_comissoes",
    label: "Metas de Vendas e Comissionamento Automático",
    values: [
      { planId: "basic", included: false, note: "Exclusivo Pro" },
      { planId: "pro", included: true, note: "Automático" }
    ]
  },
  {
    id: "support",
    label: "Nível de Suporte Técnico",
    values: [
      { planId: "basic", included: true, note: "Padrão" },
      { planId: "pro", included: true, note: "Prioritário" }
    ]
  }
];

export const planFeatureGroups: PlanFeatureGroup[] = [
  {
    id: "daily-ops",
    title: "Operação e Gestão Diária",
    subtitle: "Ambos os planos entregam o núcleo operacional de ótica para atender clientes e vender com eficiência.",
    tiers: [
      {
        planId: "basic",
        label: "Operação Essencial Completa",
        detail: "PDV rápido, emissão de OS para laboratórios, controle de receitas oftalmológicas, caixa e estoque físico."
      },
      {
        planId: "pro",
        label: "Operação + Gestão Estratégica",
        detail: "Todos os recursos do Basic integrados à análise financeira e gerencial para tomada de decisão ágil."
      }
    ]
  },
  {
    id: "dashboards",
    title: "Relatórios e Análise Financeira",
    subtitle: "Da visão essencial de vendas até a análise aprofundada de resultados gerenciais.",
    tiers: [
      {
        planId: "basic",
        label: "Visão Operacional",
        detail: "Relatórios de vendas, estoque, fluxo de caixa e contas a pagar/receber."
      },
      {
        planId: "pro",
        label: "Visão Executiva (DRE)",
        detail: "DRE Gerencial por competência e regime de caixa, lucratividade detalhada por item e filial."
      }
    ]
  },
  {
    id: "crm",
    title: "CRM e Inteligência Comercial",
    subtitle: "Ferramentas para aumentar o faturamento e a taxa de retorno dos seus clientes.",
    tiers: [
      {
        planId: "basic",
        label: "Histórico de Clientes",
        detail: "Cadastro completo, histórico de compras e prescrições médicas arquivadas."
      },
      {
        planId: "pro",
        label: "CRM Inteligente com IA",
        detail: "Insights preditivos de retorno para troca de lentes, automação pós-venda e campanhas direcionadas."
      }
    ]
  },
  {
    id: "team",
    title: "Equipe, Metas e Comissões",
    subtitle: "Acompanhamento e motivação da equipe de vendas.",
    tiers: [
      {
        planId: "basic",
        label: "Controle por Usuário",
        detail: "Acesso por perfil e permissões de segurança para cada operador."
      },
      {
        planId: "pro",
        label: "Gestão de Metas e Comissões",
        detail: "Definição de metas por filial e vendedor, acompanhamento em tempo real e cálculo automatizado de comissões."
      }
    ]
  },
  {
    id: "scale-support",
    title: "Suporte e Expansão de Rede",
    subtitle: "Condições e atendimento para cada momento do seu negócio.",
    tiers: [
      {
        planId: "basic",
        label: "Suporte Padrão",
        detail: "R$ 299,00 por loja/mês com atendimento em horário comercial e base de conhecimento completa."
      },
      {
        planId: "pro",
        label: "Suporte Prioritário",
        detail: "R$ 499,00 por loja/mês com fila de atendimento acelerada e suporte prioritário."
      }
    ]
  }
];

export const planFaq: PlanFAQItem[] = [
  {
    id: "official-plans",
    question: "Quais são os planos comerciais oficiais do HB Vision X?",
    answer:
      "O HB Vision X possui dois planos comerciais oficiais: Basic (R$ 299,00 por loja/mês) para operação essencial completa, e Pro (R$ 499,00 por loja/mês) para gestão inteligente com DRE, CRM com IA e metas."
  },
  {
    id: "pricing-per-store",
    question: "A cobrança é realizada por filial ou por empresa?",
    answer:
      "A assinatura é cobrada por filial/loja ativa. Redes com múltiplas lojas contam com desconto progressivo no faturamento consolidado."
  },
  {
    id: "upgrade-migration",
    question: "Posso começar com o plano Basic e migrar para o Pro depois?",
    answer:
      "Sim. A migração de plano é realizada de forma transparente sem perda de dados ou histórico. A alteração pode ser solicitada diretamente no painel."
  },
  {
    id: "support-difference",
    question: "Qual a diferença de suporte entre Basic e Pro?",
    answer:
      "O plano Basic inclui suporte padrão em dias úteis com tempo de resposta ágil. O plano Pro conta com fila de suporte prioritário e acompanhamento direcionado."
  }
];
