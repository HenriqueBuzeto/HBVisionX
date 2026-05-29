import type { Plan, PlanFAQItem, PlanFeatureGroup, PlanQuickMatrixRow } from "@/features/plans/types";

export const pricingPlans: Plan[] = [
  {
    id: "start",
    name: "Start",
    priceCents: 23990,
    priceLabel: "R$ 239,90",
    slogan: "Estruture sua ótica com controle e simplicidade",
    description:
      "Operação organizada para sair do caderno/Excel com um fluxo profissional completo — sem complexidade.",
    targetProfile:
      "Óticas pequenas, início de operação e equipes enxutas que querem controle sem complicação.",
    highlights: [
      "PDV rápido e fácil de usar",
      "Sistema completo para o dia a dia",
      "Estoque, OS e financeiro básico",
      "Relatórios essenciais da operação"
    ],
    benefits: [
      "Frente de caixa (PDV) rápida e fácil de usar",
      "Cadastro completo de clientes, produtos, médicos e fornecedores",
      "Controle de estoque com entradas e saídas",
      "Ordem de serviço para laboratório",
      "Financeiro básico (contas a pagar e receber)",
      "Emissão de vendas e controle de caixa",
      "Histórico completo de vendas e clientes",
      "Relatórios essenciais (vendas, estoque e financeiro)",
      "Cadastro de receitas oftalmológicas simples",
      "Registro manual de medições (DNP, altura, etc.)",
      "Entrada de notas fiscais manual",
      "Controle de descontos e condições de pagamento",
      "Sistema completo para operação do dia a dia"
    ],
    limitations: [
      "Relatórios básicos (sem análises profundas)",
      "Sem automações inteligentes",
      "Sem sugestão de compra automática",
      "Sem integração avançada com fornecedores",
      "Sem controle avançado entre filiais",
      "Suporte padrão",
      "Operação mais manual"
    ],
    cta: {
      label: "Começar com Start",
      href: "/signup?plano=start"
    }
  },
  {
    id: "pro",
    name: "Pro",
    priceCents: 33990,
    priceLabel: "R$ 339,90",
    slogan: "Aumente sua produtividade com gestão inteligente",
    description:
      "Gestão inteligente para ganhar produtividade, reduzir erro e enxergar performance — o melhor custo-benefício.",
    badge: "Mais escolhido",
    targetProfile:
      "Óticas em crescimento que querem sair da operação no escuro e tomar decisões com dados.",
    highlights: [
      "Dashboards e relatórios profissionais",
      "Entrada automática de notas (XML)",
      "Automações operacionais e margem/custo",
      "Suporte prioritário"
    ],
    benefits: [
      "Relatórios profissionais com visão detalhada",
      "Dashboard com indicadores de desempenho",
      "Análise de vendas por período, produto e vendedor",
      "Acompanhamento de metas e performance",
      "Entrada de notas fiscais automática (XML)",
      "Cálculo automático de custos e margem",
      "Automação de processos operacionais e redução de tarefas manuais",
      "Registro estruturado de medições (DNP, altura, etc.)",
      "Histórico completo de receitas oftalmológicas",
      "Organização profissional de pedidos ópticos",
      "Gestão de clientes mais inteligente e histórico detalhado de compras",
      "Base para ações de pós-venda",
      "Controle mais avançado por usuário e permissões mais refinadas",
      "Acompanhamento de vendedores",
      "Relatórios mais completos de estoque e base para decisões de compra",
      "Suporte prioritário"
    ],
    limitations: [
      "Sem sugestão automática de compra inteligente",
      "Sem controle avançado de múltiplas filiais",
      "Sem condicional entre lojas",
      "Sem visão executiva completa",
      "Sem automações avançadas"
    ],
    cta: {
      label: "Escolher Pro",
      href: "/signup?plano=pro"
    }
  },
  {
    id: "plus",
    name: "Plus",
    priceCents: 49900,
    priceLabel: "R$ 499,00",
    slogan: "Máxima performance, inteligência e escala",
    description:
      "Camada premium: decisões mais inteligentes, governança e multiunidade para crescer sem perder controle.",
    targetProfile:
      "Óticas com gestão madura, múltiplas unidades (ou plano de expansão) e alta exigência de controle.",
    highlights: [
      "Dashboard executivo e análises profundas",
      "Sugestão inteligente de compra",
      "Multiunidade + condicional entre filiais",
      "Suporte premium"
    ],
    benefits: [
      "Dashboard executivo completo e indicadores estratégicos",
      "Visão consolidada da operação e análises profundas para tomada de decisão",
      "Sugestão automática de compra baseada em vendas e estoque",
      "Reposição inteligente e redução de ruptura",
      "Automação de processos críticos",
      "Controle de múltiplas filiais e transferência entre lojas",
      "Gestão unificada da operação",
      "Condicional entre filiais: itens em trânsito com baixa automática por venda/devolução",
      "Visão inteligente de giro de produtos e desempenho",
      "Gestão óptica completa: medições avançadas e histórico por cliente",
      "CRM mais estruturado e base para fidelização",
      "Permissões avançadas e controle completo de usuários",
      "Padronização operacional e segurança",
      "Fluxo mais otimizado, maior produtividade e menos erros",
      "Suporte premium com acompanhamento mais próximo"
    ],
    cta: {
      label: "Falar com especialista",
      href: "/signup?plano=plus"
    }
  }
];

export const planQuickMatrix: PlanQuickMatrixRow[] = [
  {
    id: "xml",
    label: "Entrada de nota automática (XML)",
    values: [
      { planId: "start", included: false },
      { planId: "pro", included: true },
      { planId: "plus", included: true }
    ]
  },
  {
    id: "reports",
    label: "Relatórios avançados",
    values: [
      { planId: "start", included: false },
      { planId: "pro", included: true },
      { planId: "plus", included: true, note: "Executivo" }
    ]
  },
  {
    id: "buy-suggestion",
    label: "Sugestão de compra inteligente",
    values: [
      { planId: "start", included: false },
      { planId: "pro", included: false },
      { planId: "plus", included: true }
    ]
  },
  {
    id: "measures",
    label: "Medições ópticas estruturadas",
    values: [
      { planId: "start", included: false, note: "Manual" },
      { planId: "pro", included: true },
      { planId: "plus", included: true }
    ]
  },
  {
    id: "multiunit",
    label: "Multiunidade",
    values: [
      { planId: "start", included: false },
      { planId: "pro", included: false },
      { planId: "plus", included: true }
    ]
  },
  {
    id: "consignment",
    label: "Condicional entre filiais",
    values: [
      { planId: "start", included: false },
      { planId: "pro", included: false },
      { planId: "plus", included: true }
    ]
  },
  {
    id: "automation-level",
    label: "Automações",
    values: [
      { planId: "start", included: false, note: "Manual" },
      { planId: "pro", included: true, note: "Médio" },
      { planId: "plus", included: true, note: "Avançado" }
    ]
  },
  {
    id: "support",
    label: "Suporte",
    values: [
      { planId: "start", included: true, note: "Padrão" },
      { planId: "pro", included: true, note: "Prioritário" },
      { planId: "plus", included: true, note: "Premium" }
    ]
  }
];

export const planFeatureGroups: PlanFeatureGroup[] = [
  {
    id: "daily-ops",
    title: "Operação diária",
    subtitle: "O sistema é completo em todos os planos — o que muda é o nível de produtividade e fluidez.",
    tiers: [
      {
        planId: "start",
        label: "Operação organizada",
        detail: "Controle e simplicidade para operar bem: PDV, estoque, OS e financeiro básico com rotina profissional."
      },
      {
        planId: "pro",
        label: "Gestão inteligente",
        detail: "Mais produtividade e controle: dados, indicadores e automações operacionais para reduzir tarefas manuais."
      },
      {
        planId: "plus",
        label: "Inteligência + escala + decisão",
        detail:
          "Automação avançada, governança e multiunidade para escalar com previsibilidade — e decidir com visão executiva."
      }
    ]
  },
  {
    id: "dashboards",
    title: "Dashboards e relatórios",
    subtitle: "Da visão essencial à leitura executiva: profundidade, filtros e comparativos aumentam por plano.",
    tiers: [
      {
        planId: "start",
        label: "Visão essencial",
        detail: "Indicadores principais e relatórios essenciais para manter o controle do dia a dia."
      },
      {
        planId: "pro",
        label: "Visão gerencial",
        detail: "Comparativos, recortes e relatórios mais completos para decisões de compra, venda e equipe."
      },
      {
        planId: "plus",
        label: "Visão executiva",
        detail: "Camada estratégica com leitura mais profunda: performance, tendência e governança em escala."
      }
    ]
  },
  {
    id: "automation",
    title: "Automações",
    subtitle: "Você não perde o sistema completo — ganha inteligência para fazer mais com menos trabalho manual.",
    tiers: [
      {
        planId: "start",
        label: "Base sólida",
        detail: "Processos consistentes, com operação manual bem guiada e padrões de uso."
      },
      {
        planId: "pro",
        label: "Automações operacionais",
        detail: "Rotinas automáticas para reduzir repetição e acelerar atendimento, estoque e acompanhamento."
      },
      {
        planId: "plus",
        label: "Automações avançadas",
        detail: "Fluxos inteligentes, regras e gatilhos para operações mais exigentes e multiunidade."
      }
    ]
  },
  {
    id: "crm",
    title: "CRM e pós-venda",
    subtitle: "Relacionamento evolui de básico para estruturado e, depois, para acompanhamento premium e estratégico.",
    tiers: [
      {
        planId: "start",
        label: "Básico",
        detail: "Base de clientes organizada e rotinas essenciais de relacionamento."
      },
      {
        planId: "pro",
        label: "Estruturado",
        detail: "Mais filtros, indicadores e acompanhamento comercial para aumentar retorno e recorrência."
      },
      {
        planId: "plus",
        label: "Estratégico",
        detail: "Camada premium de acompanhamento e inteligência para maximizar valor e retenção."
      }
    ]
  },
  {
    id: "team",
    title: "Equipe, permissões e governança",
    subtitle: "Controle cresce de permissões básicas para governança e regras mais completas.",
    tiers: [
      {
        planId: "start",
        label: "Permissões básicas",
        detail: "Controle do essencial para equipe pequena com papéis simples."
      },
      {
        planId: "pro",
        label: "Permissões refinadas",
        detail: "Mais ajuste por função e melhor acompanhamento de performance e rotina."
      },
      {
        planId: "plus",
        label: "Governança avançada",
        detail: "Regras, controle e padronização para operações maiores e multiunidade."
      }
    ]
  },
  {
    id: "scale-support",
    title: "Escala e suporte",
    subtitle: "O suporte acompanha a complexidade da operação — e a capacidade de escalar aumenta com governança.",
    tiers: [
      {
        planId: "start",
        label: "Suporte padrão",
        detail: "Atendimento confiável para manter a operação rodando com estabilidade."
      },
      {
        planId: "pro",
        label: "Suporte prioritário",
        detail: "Mais agilidade na resposta e orientação para otimizar a operação e os relatórios."
      },
      {
        planId: "plus",
        label: "Suporte premium",
        detail: "Onboarding e acompanhamento mais refinado, com foco em performance, governança e escala."
      }
    ]
  }
];

export const planFaq: PlanFAQItem[] = [
  {
    id: "full-access",
    question: "Todos os planos têm acesso ao sistema completo?",
    answer:
      "Sim. Todos os planos incluem o sistema completo em nível funcional. A diferença está na profundidade: automações, inteligência de gestão, governança, escala e suporte."
  },
  {
    id: "what-changes",
    question: "O que muda de um plano para outro?",
    answer:
      "Start entrega uma operação profissional essencial. Pro adiciona produtividade, automações e visão gerencial. Plus adiciona governança avançada, recursos para escala/multiunidade e um nível superior de acompanhamento e suporte."
  },
  {
    id: "upgrade",
    question: "Posso começar no Start e migrar depois?",
    answer:
      "Pode. Você pode evoluir de plano conforme sua operação cresce, mantendo histórico e continuidade de uso."
  },
  {
    id: "commitment",
    question: "Existe fidelidade?",
    answer:
      "A contratação pode ser ajustada conforme as condições comerciais vigentes. Nosso objetivo é manter um plano que faça sentido para sua fase de operação."
  },
  {
    id: "support",
    question: "O suporte muda entre os planos?",
    answer:
      "Sim. Start tem suporte padrão, Pro tem suporte prioritário e Plus tem suporte premium com acompanhamento mais refinado."
  },
  {
    id: "multiunit",
    question: "Posso ter mais de uma loja?",
    answer:
      "A plataforma suporta evolução de operação. Para multiunidade e governança avançada, o Plus é o mais indicado."
  },
  {
    id: "plus-fit",
    question: "O plano Plus é indicado para quê?",
    answer:
      "Para operações com maior exigência de controle, múltiplas unidades (ou expansão), governança e leitura estratégica."
  },
  {
    id: "pro-fit",
    question: "O Pro é o mais recomendado para qual perfil?",
    answer:
      "Para a maioria das óticas em crescimento: quando você quer vender mais com controle, ganhar produtividade e ter visão gerencial com excelente custo-benefício."
  }
];
