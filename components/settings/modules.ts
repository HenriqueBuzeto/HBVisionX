import type { SettingsTab } from "@/components/settings/settings-module";

export function pdvTabs(): SettingsTab[] {
  return [
    {
      id: "pdv-geral",
      title: "Configurações gerais",
      href: "/settings/pdv",
      status: "pendente",
      items: [
        {
          id: "pdv-geral-identificacao-terminal",
          title: "Identificação do terminal/estação",
          description: "Nome do PDV, código interno e validação de terminal por filial.",
          scope: "caixa",
          status: "pendente"
        },
        {
          id: "pdv-geral-operacao",
          title: "Modo de operação",
          description: "Balcão, pedido, pré-venda e regras de abertura do PDV.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "pdv-geral-atalhos",
          title: "Atalhos e ergonomia",
          description: "Atalhos de teclado, foco automático e comportamento de busca.",
          scope: "caixa",
          status: "pendente"
        }
      ]
    },
    {
      id: "pdv-venda",
      title: "Venda",
      href: "/settings/pdv/sale",
      status: "pendente",
      items: [
        {
          id: "pdv-venda-cliente-obrigatorio",
          title: "Obrigatoriedade de cliente",
          description: "Consumidor final vs cliente identificado; regras por tipo de venda.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "pdv-venda-arredondamento",
          title: "Arredondamento",
          description: "Políticas de arredondamento em totais e parcelas.",
          scope: "tenant",
          status: "pendente"
        },
        {
          id: "pdv-venda-pre-venda",
          title: "Pré-venda / Orçamento",
          description: "Validade, conversão e regras de bloqueio.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "pdv-descontos",
      title: "Descontos e autorização",
      href: "/settings/pdv/discounts",
      status: "bloqueado",
      items: [
        {
          id: "pdv-descontos-limites",
          title: "Limites por perfil",
          description: "Limite percentual/valor e níveis de aprovação.",
          scope: "tenant",
          status: "bloqueado"
        },
        {
          id: "pdv-descontos-senha-supervisor",
          title: "Autorização por supervisor",
          description: "Exigir senha para descontos acima do limite.",
          scope: "filial",
          status: "bloqueado"
        },
        {
          id: "pdv-descontos-auditoria",
          title: "Auditoria de descontos",
          description: "Trilha de antes/depois e justificativa.",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "pdv-cliente-padrao",
      title: "Cliente padrão",
      href: "/settings/pdv/default-customer",
      status: "pendente",
      items: [
        {
          id: "pdv-cliente-padrao-consumidor-final",
          title: "Consumidor final",
          description: "Configurar cliente padrão e regras para CPF opcional.",
          scope: "tenant",
          status: "pendente"
        },
        {
          id: "pdv-cliente-padrao-validacoes",
          title: "Validações de cadastro",
          description: "Campos obrigatórios e normalizações (ex.: CPF).",
          scope: "tenant",
          status: "pendente"
        }
      ]
    },
    {
      id: "pdv-cancelamento",
      title: "Cancelamento / reimpressão",
      href: "/settings/pdv/cancel-reprint",
      status: "bloqueado",
      items: [
        {
          id: "pdv-cancelamento-janela",
          title: "Janela de cancelamento",
          description: "Tempo máximo, motivo obrigatório e validação por perfil.",
          scope: "filial",
          status: "bloqueado"
        },
        {
          id: "pdv-cancelamento-reimpressao",
          title: "Reimpressão controlada",
          description: "Permitir reimpressão com registro de quem/onde/quando.",
          scope: "caixa",
          status: "bloqueado"
        },
        {
          id: "pdv-cancelamento-auditoria",
          title: "Auditoria de cancelamentos",
          description: "Antes/depois, justificativa e trilha por documento.",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    }
  ];
}

export function companyTabs(): SettingsTab[] {
  return [
    {
      id: "company-data",
      title: "Dados da empresa",
      href: "/settings/company",
      status: "pendente",
      items: [
        {
          id: "company-data-identificacao",
          title: "Identificação do tenant",
          description: "Nome, status e dados básicos do tenant.",
          scope: "tenant",
          status: "pendente"
        },
        {
          id: "company-data-cadastro",
          title: "Cadastro fiscal/contábil",
          description: "Campos necessários para emissão e integrações (futuro).",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "company-branding",
      title: "Identidade visual",
      href: "/settings/company/branding",
      status: "bloqueado",
      items: [
        {
          id: "company-branding-logo",
          title: "Logo e marca",
          description: "Logo para relatórios, impressão e telas.",
          scope: "tenant",
          status: "bloqueado"
        },
        {
          id: "company-branding-cores",
          title: "Cores e tema",
          description: "Padronização visual do sistema (quando aplicável).",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "company-preferences",
      title: "Preferências gerais",
      href: "/settings/company/preferences",
      status: "pendente",
      items: [
        {
          id: "company-preferences-locale",
          title: "Localização",
          description: "Fuso horário, moeda e padrões de formatação.",
          scope: "tenant",
          status: "pendente"
        },
        {
          id: "company-preferences-notificacoes",
          title: "Notificações",
          description: "Alertas operacionais e fiscais (futuro).",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    }
  ];
}

export function branchesTabs(): SettingsTab[] {
  return [
    {
      id: "branches-list",
      title: "Lista de filiais",
      href: "/settings/branches",
      status: "pendente",
      items: [
        {
          id: "branches-list-consulta",
          title: "Consulta e detalhe",
          description: "Listagem com acesso ao detalhe da filial.",
          scope: "tenant",
          status: "pendente"
        }
      ]
    },
    {
      id: "branches-config",
      title: "Configurações por filial",
      href: "/settings/branches/config",
      status: "pendente",
      items: [
        {
          id: "branches-config-endereco",
          title: "Endereço e dados operacionais",
          description: "Dados da filial e validações por operação.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "branches-config-fiscal",
          title: "Configuração fiscal da filial",
          description: "Ambiente, emitente, CSC e séries (via módulo Fiscal).",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "branches-rules",
      title: "Regras operacionais",
      href: "/settings/branches/rules",
      status: "bloqueado",
      items: [
        {
          id: "branches-rules-pdv",
          title: "Regras do PDV por filial",
          description: "Restrições, limites e comportamentos por unidade.",
          scope: "filial",
          status: "bloqueado"
        },
        {
          id: "branches-rules-caixa",
          title: "Regras do caixa por filial",
          description: "Sangria, suprimento, conferência e permissões.",
          scope: "filial",
          status: "bloqueado"
        }
      ]
    }
  ];
}

export function fiscalTabs(): SettingsTab[] {
  return [
    {
      id: "fiscal-status",
      title: "Status fiscal",
      href: "/settings/fiscal",
      status: "pendente",
      items: [
        {
          id: "fiscal-status-ambiente",
          title: "Ambiente configurado",
          description: "Homologação/Produção e sinalização clara no PDV.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "fiscal-status-provider",
          title: "Provider fiscal ativo",
          description: "FocusNFe ou provedor equivalente com credenciais válidas.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "fiscal-status-nfce",
          title: "NFC-e pronta",
          description: "CSC, série/numeração e emitente válidos.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "fiscal-certificado",
      title: "Certificado digital",
      href: "/settings/fiscal/certificate",
      status: "bloqueado",
      items: [
        {
          id: "fiscal-certificado-arquivo",
          title: "Certificado instalado",
          description: "Upload/armazenamento seguro e rotação controlada.",
          scope: "filial",
          status: "bloqueado"
        },
        {
          id: "fiscal-certificado-validade",
          title: "Validade e alertas",
          description: "Avisos de expiração e bloqueio preventivo (quando aplicável).",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "fiscal-nfce",
      title: "NFC-e",
      href: "/settings/fiscal/nfce",
      status: "pendente",
      items: [
        {
          id: "fiscal-nfce-csc",
          title: "CSC configurado",
          description: "CSC Id + token por filial.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "fiscal-nfce-emitente",
          title: "Emitente",
          description: "CNPJ/IE/CRT e dados fiscais mínimos.",
          scope: "tenant",
          status: "pendente"
        },
        {
          id: "fiscal-nfce-series",
          title: "Série e numeração",
          description: "Série NFC-e e próximo número com trava transacional.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "fiscal-nfe",
      title: "NF-e",
      href: "/settings/fiscal/nfe",
      status: "bloqueado",
      items: [
        {
          id: "fiscal-nfe-habilitacao",
          title: "Habilitação NF-e",
          description: "Parâmetros de emissão e séries específicas.",
          scope: "filial",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "fiscal-series",
      title: "Série e numeração",
      href: "/settings/fiscal/series",
      status: "pendente",
      items: [
        {
          id: "fiscal-series-controle",
          title: "Controle de numeração",
          description: "Bloqueio de concorrência e trilha de alterações.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "fiscal-tributacao",
      title: "Tributação padrão",
      href: "/settings/fiscal/tax",
      status: "bloqueado",
      items: [
        {
          id: "fiscal-tributacao-regras",
          title: "Regras tributárias padrão",
          description: "Padrões por CRT/UF e exceções por produto (futuro).",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "fiscal-contingencia",
      title: "Contingência",
      href: "/settings/fiscal/contingency",
      status: "bloqueado",
      items: [
        {
          id: "fiscal-contingencia-modos",
          title: "Modos e acionamento",
          description: "Regras de fallback e registro de eventos.",
          scope: "filial",
          status: "bloqueado"
        }
      ]
    }
  ];
}

export function cashTabs(): SettingsTab[] {
  return [
    {
      id: "cash-geral",
      title: "Abertura e fechamento",
      href: "/settings/cash",
      status: "pendente",
      items: [
        {
          id: "cash-geral-sessao",
          title: "Sessão de caixa",
          description: "Regras de abertura/fechamento e validações por perfil.",
          scope: "filial",
          status: "pendente"
        },
        {
          id: "cash-geral-saldo-inicial",
          title: "Saldo inicial",
          description: "Obrigatoriedade, limites e conferência.",
          scope: "caixa",
          status: "pendente"
        }
      ]
    },
    {
      id: "cash-sangria",
      title: "Sangria e suprimento",
      href: "/settings/cash/withdraw-supply",
      status: "bloqueado",
      items: [
        {
          id: "cash-sangria-motivo",
          title: "Motivo obrigatório",
          description: "Exigir motivo, valor mínimo e autorização.",
          scope: "filial",
          status: "bloqueado"
        },
        {
          id: "cash-sangria-auditoria",
          title: "Auditoria e trilha",
          description: "Registro detalhado por evento e usuário.",
          scope: "tenant",
          status: "bloqueado"
        }
      ]
    },
    {
      id: "cash-conferencia",
      title: "Conferência",
      href: "/settings/cash/reconciliation",
      status: "pendente",
      items: [
        {
          id: "cash-conferencia-diferencas",
          title: "Tratamento de diferenças",
          description: "Regras para sobra/falta e aprovação.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "cash-relatorios",
      title: "Relatórios de caixa",
      href: "/settings/cash/reports",
      status: "pendente",
      items: [
        {
          id: "cash-relatorios-modelos",
          title: "Modelos e filtros",
          description: "Fechamento, movimentações e auditoria.",
          scope: "tenant",
          status: "pendente"
        }
      ]
    }
  ];
}

export function printingTabs(): SettingsTab[] {
  return [
    {
      id: "printing-impressoras",
      title: "Impressoras",
      href: "/settings/printing",
      status: "pendente",
      items: [
        {
          id: "printing-mapeamento-terminal",
          title: "Mapeamento por terminal",
          description: "Definir impressora padrão por Caixa/PDV.",
          scope: "caixa",
          status: "pendente"
        }
      ]
    },
    {
      id: "printing-cupom",
      title: "Cupom 80mm",
      href: "/settings/printing/coupon-80mm",
      status: "pendente",
      items: [
        {
          id: "printing-cupom-layout",
          title: "Layout e informações",
          description: "Cabeçalho/rodapé, dados fiscais e mensagens.",
          scope: "tenant",
          status: "pendente"
        }
      ]
    },
    {
      id: "printing-danfe",
      title: "DANFE NFC-e",
      href: "/settings/printing/danfe-nfce",
      status: "pendente",
      items: [
        {
          id: "printing-danfe-params",
          title: "Parâmetros de impressão",
          description: "Logo, margens e reimpressão.",
          scope: "filial",
          status: "pendente"
        }
      ]
    },
    {
      id: "printing-comprovantes",
      title: "Comprovantes",
      href: "/settings/printing/receipts",
      status: "pendente",
      items: [
        {
          id: "printing-comprovantes-pagamento",
          title: "Comprovantes de pagamento",
          description: "Impressão automática por meio de pagamento.",
          scope: "caixa",
          status: "pendente"
        }
      ]
    },
    {
      id: "printing-layout",
      title: "Layout de impressão",
      href: "/settings/printing/layout",
      status: "pendente",
      items: [
        {
          id: "printing-layout-identidade",
          title: "Identidade visual",
          description: "Logo, fontes e mensagens padrão.",
          scope: "tenant",
          status: "pendente"
        }
      ]
    }
  ];
}
