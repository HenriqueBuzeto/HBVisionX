"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { cn } from "@/utils/cn";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Badge } from "@/components/ui/badge";
import {
  LayoutDashboard,
  FolderPlus,
  ShoppingCart,
  DollarSign,
  BarChart3,
  Settings,
  SlidersHorizontal,
  ChevronDown,
  Eye,
  FlaskConical,
  Boxes,
  PackagePlus,
  FileText,
  Users,
  Globe,
  HelpCircle,
  Sparkles
} from "lucide-react";
import { useLayout } from "@/components/providers/LayoutProvider";
import { usePermissions } from "@/hooks/usePermissions";

type SidebarItemType = "page" | "submenu";

type SidebarChildType = "page" | "submenu";

type SidebarChild = {
  id: string;
  label: string;
  type?: SidebarChildType;
  href?: string;
  children?: SidebarChild[];
  openInNewTab?: boolean;
  comingSoon?: boolean;
  comingSoonDescription?: string;
};

type SidebarItem = {
  id: string;
  label: string;
  icon: React.ComponentType<React.SVGProps<SVGSVGElement>>;
  type: SidebarItemType;
  href?: string;
  children?: SidebarChild[];
  group?: string;
};

type SidebarItemWithGroup = SidebarItem & { group: string };

const SIDEBAR_GROUPS: Record<string, string> = {
  principal: "Principal",
  operacao: "Operação",
  optica: "Óptica",
  financeiro: "Financeiro & Fiscal",
  relacionamento: "Relacionamento",
  sistema: "Sistema",
};

const SIDEBAR_ITEMS: SidebarItemWithGroup[] = [
  {
    id: "dashboard",
    group: "principal",
    label: "Dashboard",
    icon: LayoutDashboard,
    type: "submenu",
    children: [
      { id: "dashboard-visao-geral", label: "Visão geral", href: "/dashboard" },
      { id: "dashboard-indicadores", label: "Indicadores", href: "/dashboard/indicadores" },
      { id: "dashboard-agenda", label: "Agenda do dia", href: "/dashboard/agenda" },
      { id: "dashboard-pedidos-pendentes", label: "Pedidos pendentes", href: "/dashboard/pedidos-pendentes" },
      { id: "dashboard-alertas", label: "Alertas", href: "/dashboard/alertas" },
      { id: "dashboard-resumo-financeiro", label: "Resumo financeiro", href: "/dashboard/resumo-financeiro" }
    ]
  },
  {
    id: "cadastros",
    group: "operacao",
    label: "Cadastros",
    icon: FolderPlus,
    type: "submenu",
    children: [
      // Pessoas
      {
        id: "cadastros-clientes",
        label: "Clientes",
        type: "submenu",
        children: [
          { id: "cadastros-clientes-lista", label: "Clientes", href: "/cadastros/clientes" },
          { id: "cadastros-convenios", label: "Convênios", href: "/cadastros/clientes/convenios" },
          {
            id: "cadastros-empresas-conveniadas",
            label: "Empresas conveniadas",
            comingSoon: true,
            comingSoonDescription: "Cadastro de empresas vinculadas a convênios será liberado em breve."
          },
          {
            id: "cadastros-dependentes",
            label: "Dependentes",
            comingSoon: true,
            comingSoonDescription: "Gestão de dependentes por cliente será liberada em breve."
          },
          {
            id: "cadastros-grupos-clientes",
            label: "Grupos de clientes",
            href: "/cadastros/clientes/grupos-clientes"
          },
          {
            id: "cadastros-clientes-tags",
            label: "Tags",
            href: "/cadastros/clientes/tags"
          },
          {
            id: "cadastros-clientes-origens",
            label: "Origens",
            href: "/cadastros/clientes/origens"
          },
          {
            id: "cadastros-clientes-profissoes",
            label: "Profissões",
            href: "/cadastros/clientes/profissoes"
          },
          {
            id: "cadastros-clientes-condicoes-pagamento",
            label: "Condições de pagamento",
            href: "/cadastros/clientes/condicoes-pagamento"
          },
          {
            id: "cadastros-clientes-tabelas-desconto",
            label: "Tabelas de desconto",
            href: "/cadastros/clientes/tabelas-desconto"
          },
          {
            id: "cadastros-clientes-limites-credito",
            label: "Limites de crédito",
            href: "/cadastros/clientes/limites-credito"
          },
          {
            id: "cadastros-clientes-aniversariantes",
            label: "Aniversariantes",
            href: "/cadastros/clientes/aniversariantes"
          },
          {
            id: "cadastros-clientes-lgpd",
            label: "LGPD",
            href: "/cadastros/clientes/lgpd"
          },
          {
            id: "cadastros-clientes-bloqueios",
            label: "Bloqueios",
            href: "/cadastros/clientes/bloqueios"
          }
        ]
      },
      { id: "cadastros-fornecedores", label: "Fornecedores", href: "/cadastros/fornecedores" },
      { id: "cadastros-medicos", label: "Médicos", href: "/cadastros/medicos" },
      { id: "cadastros-laboratorios", label: "Laboratórios", href: "/cadastros/laboratorios" },
      { id: "cadastros-usuarios", label: "Usuários", href: "/cadastros/usuarios" },
      { id: "cadastros-cargos", label: "Cargos", href: "/cadastros/cargos" },
      // Estrutura
      { id: "cadastros-empresas", label: "Empresas", href: "/cadastros/empresas" },
      { id: "cadastros-filiais", label: "Filiais", href: "/cadastros/filiais" },
      // Produtos
      {
        id: "cadastros-produtos",
        label: "Produtos",
        type: "submenu",
        children: [
          { id: "cadastros-produtos-lista", label: "Produtos", href: "/cadastros/produtos" },
          { id: "cadastros-taxonomia", label: "Taxonomia Comercial", href: "/cadastros/taxonomia" },
          { id: "cadastros-marcas", label: "Marcas & Modelos", href: "/cadastros/marcas" },
          { id: "cadastros-colecoes", label: "Coleções", href: "/cadastros/colecoes" },
          { id: "cadastros-atributos-opticos", label: "Atributos Ópticos", href: "/cadastros/atributos-opticos" },
          { id: "cadastros-catalogo-lentes", label: "Catálogo de Lentes", href: "/cadastros/catalogo-lentes" },
          {
            id: "cadastros-tabela-desconto",
            label: "Tabela de desconto",
            href: "/cadastros/clientes/tabelas-desconto"
          },
          { id: "cadastros-tabelas-preco", label: "Tabelas de preço", href: "/cadastros/tabelas-preco" },
          {
            id: "cadastros-servicos",
            label: "Serviços",
            comingSoon: true,
            comingSoonDescription: "O catálogo e gestão de ordens de serviços ópticos avulsos está em fase de homologação."
          }
        ]
      },
      
    ]
  },
  {
    id: "comercial",
    group: "operacao",
    label: "Comercial",
    icon: ShoppingCart,
    type: "submenu",
    children: [
      { id: "comercial-balcao", label: "Balcão (Atendimento)", href: "/pdv/balcao", openInNewTab: true },
      {
        id: "comercial-ordens-servico",
        label: "Ordens de Serviço",
        type: "submenu",
        children: [
          { id: "comercial-os-todas", label: "Todas as OS", href: "/comercial/ordens-servico" },
          { id: "comercial-os-kanban", label: "Montagem & Laboratório", href: "/comercial/montagem" },
          { id: "comercial-os-tv", label: "Modo TV", href: "/comercial/montagem/tv", openInNewTab: true }
        ]
      },
      { id: "comercial-pdv", label: "PDV (Caixa / NFC-e)", href: "/pdv/nfce", openInNewTab: true },
      { id: "comercial-orcamentos", label: "Orçamentos", href: "/comercial/orcamentos" },
      { id: "comercial-caixa-gestao", label: "Gestão de Caixa", href: "/financeiro/caixa" },
      {
        id: "comercial-vendas-submenu",
        label: "Vendas",
        type: "submenu",
        children: [
          { id: "comercial-vendas-manutencao", label: "Manutenção de vendas", href: "/comercial/vendas/manutencao" },
          { id: "comercial-vendas-relatorios", label: "Relatórios de vendas", href: "/relatorios/comercial" },
          { id: "comercial-vendas-por-periodo", label: "Vendas por período", href: "/relatorios/comercial?filtro=periodo" },
          { id: "comercial-vendas-por-cliente", label: "Vendas por clientes", href: "/relatorios/comercial?filtro=cliente" },
          { id: "comercial-vendas-por-vendedor", label: "Vendas por vendedor", href: "/relatorios/comercial?filtro=vendedor" }
        ]
      },
      { id: "comercial-trocas-devolucoes", label: "Trocas e devoluções", href: "/comercial/trocas-devolucoes" },
      { id: "comercial-comissoes", label: "Comissões", href: "/comercial/comissoes" },
      { id: "comercial-metas-vendedores", label: "Metas de vendedores", href: "/comercial/metas" },
      { id: "comercial-convenios", label: "Convênios", href: "/comercial/convenios" },
      { id: "comercial-vale-presente", label: "Vale presente", href: "/comercial/vale-presente" },
      { id: "crm-clv-fidelizacao", label: "CLV & Fidelização", href: "/crm/clv-fidelizacao" },
      { id: "comercial-pricing", label: "Pricing & Margem", href: "/comercial/pricing" }
    ]
  },
  {
    id: "optica",
    group: "optica",
    label: "Óptica",
    icon: Eye,
    type: "submenu",
    children: [
      {
        id: "optica-receitas",
        label: "Receitas oftalmológicas",
        comingSoon: true,
        comingSoonDescription: "O módulo clínico de prescrições e receitas oftalmológicas está em fase de homologação."
      },
      {
        id: "optica-historico-receitas",
        label: "Histórico de receitas",
        comingSoon: true,
        comingSoonDescription: "A evolução histórica e comparativo refrativo do paciente está em desenvolvimento."
      },
      {
        id: "optica-medidas-cliente",
        label: "Medidas do cliente",
        comingSoon: true,
        comingSoonDescription: "O registro de DNP, altura de montagem e parâmetros pupilométricos será liberado em breve."
      },
      {
        id: "optica-simulacao-lentes",
        label: "Simulação de lentes",
        comingSoon: true,
        comingSoonDescription: "O simulador 3D de espessuras, diâmetros e tratamentos está em desenvolvimento."
      },
      {
        id: "optica-adaptacao-lentes",
        label: "Adaptação de lentes",
        comingSoon: true,
        comingSoonDescription: "O protocolo clínico de adaptação de multifocais e lentes de contato está em homologação."
      },
      {
        id: "optica-garantias",
        label: "Garantias",
        comingSoon: true,
        comingSoonDescription: "A gestão de certificados de autenticidade e garantias ópticas será disponibilizada em breve."
      },
      {
        id: "optica-retornos",
        label: "Retornos",
        comingSoon: true,
        comingSoonDescription: "O agendamento e controle de revisões refrativas periódicas está em desenvolvimento."
      }
    ]
  },
  {
    id: "ordens-laboratorio",
    group: "operacao",
    label: "Ordens e Laboratório",
    icon: FlaskConical,
    type: "submenu",
    children: [
      { id: "ordens-os", label: "Ordens de serviço", href: "/comercial/ordens-servico" },
      { id: "ordens-status", label: "Fila de produção (Kanban)", href: "/laboratorio/fila-producao" },
      { id: "ordens-fila", label: "Bancada de montagem", href: "/comercial/montagem" },
      { id: "ordens-conferencia", label: "Conferência técnica", href: "/laboratorio/conferencia-tecnica" },
      {
        id: "ordens-pedidos-lab",
        label: "Pedidos ao laboratório",
        comingSoon: true,
        comingSoonDescription: "O fluxo transacional de emissão e envio de pedidos de lentes ao laboratório está em desenvolvimento. Para gerenciar os fornecedores de laboratório, acesse Cadastros > Laboratórios."
      },
      {
        id: "ordens-itens",
        label: "Itens da ordem",
        comingSoon: true,
        comingSoonDescription: "A visualização desagregada de componentes por lote está em desenvolvimento."
      },
      {
        id: "ordens-acompanhamento",
        label: "Acompanhamento do laboratório",
        comingSoon: true,
        comingSoonDescription: "O portal de tracking em tempo real de parceiros externos está em homologação."
      },
      {
        id: "ordens-remessas",
        label: "Remessas",
        comingSoon: true,
        comingSoonDescription: "O controle de malotes, romaneios e remessas para laboratórios terceirizados será liberado em breve."
      },
      {
        id: "ordens-entregas",
        label: "Entregas",
        comingSoon: true,
        comingSoonDescription: "O módulo de protocolo de entrega e conferência de retirada pelo cliente está em desenvolvimento."
      }
    ]
  },
  {
    id: "estoque",
    group: "operacao",
    label: "Estoque",
    icon: Boxes,
    type: "submenu",
    children: [
      { id: "estoque-geral", label: "Estoque geral", href: "/estoque/geral" },
      { id: "estoque-filial", label: "Estoque por filial", href: "/estoque/por-filial" },
      { id: "estoque-movimentacoes", label: "Movimentações", href: "/estoque/movimentacoes" },
      {
        id: "estoque-ajustes",
        label: "Ajustes",
        href: "/estoque/ajustes"
      },
      {
        id: "estoque-transferencias",
        label: "Transferências",
        href: "/estoque/transferencias"
      },
      {
        id: "estoque-reservas",
        label: "Reservas",
        href: "/estoque/reservas"
      },
      {
        id: "estoque-inventarios",
        label: "Inventário",
        href: "/estoque/inventario"
      },
      {
        id: "estoque-condicional",
        label: "Condicional",
        href: "/estoque/condicional"
      },
      {
        id: "estoque-consignacao",
        label: "Consignação",
        href: "/estoque/consignacao"
      },
      {
        id: "estoque-minimo",
        label: "Estoque mínimo",
        href: "/estoque/minimo"
      },
      {
        id: "estoque-parados",
        label: "Produtos parados",
        href: "/estoque/parados"
      },
      {
        id: "estoque-giro",
        label: "Giro de estoque",
        href: "/estoque/giro"
      },
      {
        id: "estoque-alertas",
        label: "Alertas",
        href: "/estoque/alertas"
      },
      {
        id: "estoque-auditoria",
        label: "Auditoria",
        href: "/estoque/auditoria"
      }
    ]
  },
  {
    id: "compras",
    group: "operacao",
    label: "Compras",
    icon: PackagePlus,
    type: "submenu",
    children: [
      { id: "compras-pedido", label: "Pedido de compra", href: "/compras/pedidos-compra" },
      { id: "compras-entrada", label: "Entrada de mercadorias", href: "/compras/recebimentos" },
      { id: "compras-importacao-xml", label: "Importação XML", href: "/compras/importacao-xml" },
      { id: "compras-conferencia", label: "Conferência de nota", href: "/compras/conferencias" },
      { id: "compras-devolucao", label: "Devolução ao fornecedor", href: "/compras/devolucoes" },
      { id: "compras-historico", label: "Histórico de compras", href: "/compras/historico-precos" }
    ]
  },
  {
    id: "financeiro",
    group: "financeiro",
    label: "Financeiro",
    icon: DollarSign,
    type: "submenu",
    children: [
      { id: "financeiro-caixa", label: "Caixa", href: "/financeiro/caixa" },
      { id: "financeiro-mensalidades", label: "Mensalidades", href: "/financeiro/mensalidades" },
      {
        id: "financeiro-contas-receber-submenu",
        label: "Contas a receber",
        type: "submenu",
        children: [
          { id: "financeiro-contas-receber", label: "Contas a receber", href: "/financeiro/contas-receber" },
          { id: "financeiro-contas-receber-manutencao", label: "Manutenção", href: "/financeiro/contas-receber/manutencao" },
          { id: "financeiro-contas-receber-relatorios", label: "Relatórios", href: "/relatorios/financeiro?aba=receber" }
        ]
      },
      {
        id: "financeiro-contas-pagar-submenu",
        label: "Contas a pagar",
        type: "submenu",
        children: [
          { id: "financeiro-contas-pagar", label: "Contas a pagar", href: "/financeiro/contas-pagar" },
          { id: "financeiro-contas-pagar-manutencao", label: "Manutenção", href: "/financeiro/contas-pagar/manutencao" },
          { id: "financeiro-contas-pagar-relatorios", label: "Relatórios", href: "/relatorios/financeiro?aba=pagar" }
        ]
      },
      { id: "financeiro-fluxo-caixa", label: "Fluxo de caixa", href: "/financeiro/fluxo-caixa" },
      { id: "financeiro-plano-contas", label: "Plano de contas", href: "/financeiro/plano-contas" },
      { id: "financeiro-centro-custos", label: "Centro de custos", href: "/financeiro/centro-custos" },
      { id: "financeiro-conciliacao", label: "Conciliação bancária", href: "/financeiro/conciliacao" },
      { id: "financeiro-dre", label: "DRE simplificado", href: "/financeiro/dre" },
      { id: "financeiro-orcamento", label: "Orçamento (Budget vs Actual)", href: "/financeiro/orcamento" },
      { id: "financeiro-forecast", label: "Forecast & Cenários", href: "/financeiro/forecast" },
      { id: "financeiro-tesouraria", label: "Tesouraria & Liquidez", href: "/financeiro/tesouraria" },
      { id: "financeiro-cobranca", label: "Cobrança & Recuperação", href: "/financeiro/cobranca" }
    ]
  },
  {
    id: "fiscal",
    group: "financeiro",
    label: "Fiscal",
    icon: FileText,
    type: "submenu",
    children: [
      { id: "fiscal-configuracao", label: "Configuração fiscal", href: "/settings/fiscal" },
      { id: "fiscal-certificado", label: "Certificado digital", href: "/settings/fiscal/certificate" },
      { id: "fiscal-nfce", label: "Configuração NFC-e", href: "/settings/fiscal/nfce" },
      { id: "fiscal-nfe", label: "Configuração NF-e", href: "/settings/fiscal/nfe" },
      { id: "fiscal-regras", label: "Regras tributárias & Alíquotas", href: "/settings/fiscal/tax" },
      { id: "fiscal-xml-emitidos", label: "Documentos & XMLs Emitidos", href: "/fiscal/documentos?tipo=emitidos" },
      {
        id: "fiscal-xml-recebidos",
        label: "Documentos Recebidos (DF-e)",
        comingSoon: true,
        comingSoonDescription: "A manifestação do destinatário e importação automática de NF-e recebidas via webservice SEFAZ está em desenvolvimento."
      },
      {
        id: "fiscal-natureza",
        label: "Natureza de operação",
        comingSoon: true,
        comingSoonDescription: "O catálogo centralizado de naturezas de operação (CFOP/CST) está integrado nas Regras Tributárias e terá tela independente em breve."
      },
      {
        id: "fiscal-cfop",
        label: "Tabela CFOP",
        comingSoon: true,
        comingSoonDescription: "A tabela e validação de CFOPs está em homologação com o motor tributário nacional."
      },
      {
        id: "fiscal-ncm",
        label: "Classificação NCM",
        comingSoon: true,
        comingSoonDescription: "A consulta e atualização automática da tabela IBPT/NCM será disponibilizada em breve."
      },
      {
        id: "fiscal-cancelamentos",
        label: "Cancelamentos",
        comingSoon: true,
        comingSoonDescription: "O cancelamento de NF-e/NFC-e é realizado diretamente nos detalhes do documento em 'Documentos Fiscais'."
      },
      {
        id: "fiscal-carta-correcao",
        label: "Carta de correção",
        comingSoon: true,
        comingSoonDescription: "A emissão de CC-e é executada diretamente através do menu de ações do documento autorizado em 'Documentos Fiscais'."
      },
      {
        id: "fiscal-inutilizacao",
        label: "Inutilização",
        comingSoon: true,
        comingSoonDescription: "O processo de inutilização de numeração e quebra de sequência fiscal está em desenvolvimento."
      }
    ]
  },
  {
    id: "crm-pos-venda",
    group: "relacionamento",
    label: "CRM / Pós-venda",
    icon: Users,
    type: "submenu",
    children: [
      { id: "crm-carteira", label: "Carteira de clientes", href: "/crm/carteira-clientes" },
      { id: "crm-historico", label: "Histórico do cliente", href: "/crm/historico-cliente" },
      { id: "crm-campanhas", label: "Campanhas", href: "/crm/campanhas" },
      { id: "crm-lembretes", label: "Lembretes de retorno", href: "/crm/lembretes-retorno" },
      { id: "crm-aniversariantes", label: "Aniversariantes", href: "/crm/aniversariantes" },
      { id: "crm-fidelidade", label: "Fidelidade", href: "/crm/fidelidade" },
      { id: "crm-indicacoes", label: "Indicações", href: "/crm/indicacoes" },
      { id: "crm-pos-venda", label: "Pós-venda", href: "/crm/pos-venda" },
      { id: "crm-pesquisa", label: "Pesquisa de satisfação", href: "/crm/pesquisa-satisfacao" }
    ]
  },
  {
    id: "relatorios",
    group: "sistema",
    label: "Relatórios",
    icon: BarChart3,
    type: "submenu",
    children: [
      {
        id: "relatorios-executivos-submenu",
        label: "Gestão & BI",
        type: "submenu",
        children: [
          { id: "relatorios-executivos-bi", label: "Visão Executiva & BI", href: "/relatorios/bi" },
          { id: "relatorios-executivos-filiais", label: "Comparativo de Filiais", href: "/relatorios/bi?tab=filiais" },
          { id: "relatorios-metas", label: "Metas & Performance", href: "/relatorios/bi?tab=metas" }
        ]
      },
      {
        id: "relatorios-comerciais-submenu",
        label: "Vendas & Comercial",
        type: "submenu",
        children: [
          { id: "relatorios-comerciais", label: "Vendas Consolidadas", href: "/relatorios/comercial" },
          { id: "relatorios-vendas-produtos", label: "Análise por Produto", href: "/relatorios/comercial" },
          { id: "relatorios-vendas-marcas", label: "Vendas por Marca & Linha", href: "/relatorios/comercial" },
          { id: "relatorios-orcamentos", label: "Orçamentos & Conversão", href: "/relatorios/comercial" },
          { id: "relatorios-pdv-caixa", label: "Balcão PDV & Cupons", href: "/relatorios/comercial" },
          { id: "relatorios-comissoes", label: "Comissões de Vendedores", href: "/relatorios/comercial" }
        ]
      },
      {
        id: "relatorios-clientes-submenu",
        label: "Clientes & CRM",
        type: "submenu",
        children: [
          { id: "relatorios-clientes", label: "Base de Clientes & RFM", href: "/relatorios/clientes" },
          { id: "relatorios-clientes-clv", label: "CLV & Retenção (Cohorts)", href: "/relatorios/clientes" },
          { id: "relatorios-clientes-sem-compra", label: "Inativos & Recuperação", href: "/relatorios/clientes" },
          { id: "relatorios-convenios", label: "Convênios & Parcerias", href: "/relatorios/clientes" }
        ]
      },
      {
        id: "relatorios-estoque-submenu",
        label: "Estoque & Suprimentos",
        type: "submenu",
        children: [
          { id: "relatorios-estoque", label: "Posição & Disponibilidade", href: "/relatorios/estoque" },
          { id: "relatorios-estoque-giro", label: "Giro, Cobertura & Curva ABC", href: "/relatorios/estoque" },
          { id: "relatorios-kardex", label: "Kardex & Movimentações", href: "/relatorios/estoque" },
          { id: "relatorios-compras-fornecedores", label: "Compras & Fornecedores", href: "/relatorios/estoque" },
          { id: "relatorios-inventario", label: "Inventário & Acuracidade", href: "/relatorios/estoque" }
        ]
      },
      {
        id: "relatorios-opticos-submenu",
        label: "Laboratório & OS",
        type: "submenu",
        children: [
          { id: "relatorios-opticos-os", label: "Painel de Ordens de Serviço", href: "/relatorios/laboratorio" },
          { id: "relatorios-opticos-sla", label: "SLA de Montagem & Lab", href: "/relatorios/laboratorio?tab=sla" },
          { id: "relatorios-opticos-refacoes", label: "Retrabalhos & Inspeção", href: "/relatorios/laboratorio?tab=retrabalho" },
          { id: "relatorios-opticos-lentes", label: "Volume por Índice & Tratamento", href: "/relatorios/laboratorio?tab=mix-optico" }
        ]
      },
      {
        id: "relatorios-financeiros-submenu",
        label: "Financeiro & DRE",
        type: "submenu",
        children: [
          { id: "relatorios-financeiros", label: "Painel Financeiro Geral", href: "/relatorios/financeiro" },
          { id: "relatorios-receber", label: "Contas a Receber & Aging", href: "/relatorios/financeiro" },
          { id: "relatorios-pagar", label: "Contas a Pagar & Compromissos", href: "/relatorios/financeiro" },
          { id: "relatorios-fluxo-caixa", label: "Fluxo de Caixa (Real x Proj)", href: "/relatorios/financeiro" },
          { id: "relatorios-dre", label: "DRE Gerencial por Filial", href: "/relatorios/financeiro" },
          { id: "relatorios-conciliacao", label: "Conciliação & Auditoria Caixa", href: "/relatorios/financeiro" }
        ]
      },
      {
        id: "relatorios-governanca-submenu",
        label: "Auditoria & Governança",
        type: "submenu",
        children: [
          { id: "relatorios-auditoria-seguranca", label: "Auditoria & Timeline", href: "/relatorios/governanca?tab=auditoria" },
          { id: "relatorios-permissoes-enterprise", label: "Permissões Enterprise", href: "/relatorios/governanca?tab=permissoes" },
          { id: "relatorios-qualidade-catalogo", label: "Qualidade do Catálogo", href: "/relatorios/governanca?tab=catalogo" },
          { id: "relatorios-qualidade-dados", label: "Qualidade de Dados", href: "/relatorios/governanca?tab=dados" },
          { id: "relatorios-integridade-tecnica", label: "Integridade Técnica & OCC", href: "/relatorios/governanca?tab=integridade" },
          { id: "relatorios-excecoes-radar", label: "Radar de Exceções", href: "/relatorios/governanca?tab=excecoes" }
        ]
      }
    ]
  },
  {
    id: "ecommerce",
    group: "sistema",
    label: "E-commerce",
    icon: Globe,
    type: "submenu",
    children: [
      { id: "ecommerce-catalogo", label: "Catálogo", href: "/ecommerce/catalogo" },
      { id: "ecommerce-produtos-publicados", label: "Produtos publicados", href: "/ecommerce/produtos-publicados" },
      { id: "ecommerce-pedidos-online", label: "Pedidos online", href: "/ecommerce/pedidos-online" },
      { id: "ecommerce-estoque-site", label: "Estoque do site", href: "/ecommerce/estoque-site" },
      { id: "ecommerce-sincronizacao", label: "Sincronização ERP x Loja", href: "/ecommerce/sincronizacao" },
      { id: "ecommerce-cupons", label: "Cupons", href: "/ecommerce/cupons" },
      { id: "ecommerce-clientes-online", label: "Clientes online", href: "/ecommerce/clientes-online" }
    ]
  },
  {
    id: "administracao",
    group: "sistema",
    label: "Administração",
    icon: Settings,
    type: "submenu",
    children: [
      { id: "admin-usuarios-perfis", label: "Usuários & Acessos", href: "/administracao/usuarios-perfis" },
      { id: "admin-perfis", label: "Grupos de Acesso", href: "/administracao/perfis" },
      { id: "admin-permissoes", label: "Catálogo de Permissões", href: "/administracao/permissoes" },
      { id: "admin-auditoria", label: "Auditoria de Segurança", href: "/administracao/auditoria" },
      { id: "admin-politicas-seguranca", label: "Políticas de Segurança", href: "/administracao/politicas-seguranca" },
      { id: "admin-sessoes", label: "Sessões Ativas", href: "/administracao/sessoes" },
      { id: "admin-logs", label: "Logs do Sistema", href: "/administracao/logs" },
      { id: "admin-configuracoes", label: "Configurações Gerais", href: "/administracao/configuracoes" },
      { id: "admin-integracoes", label: "Integrações", href: "/administracao/integracoes" },
      { id: "admin-webhooks", label: "Webhooks", href: "/administracao/webhooks" },
      { id: "admin-api-keys", label: "API Keys", href: "/administracao/api-keys" },
      { id: "admin-backup", label: "Backup & Exportação", href: "/administracao/backup" },
      { id: "admin-migracoes", label: "Migrações", href: "/administracao/migracoes" },
      { id: "admin-monitoramento", label: "Monitoramento", href: "/administracao/monitoramento" }
    ]
  },
  {
    id: "configuracoes",
    group: "sistema",
    label: "Configurações",
    icon: SlidersHorizontal,
    type: "submenu",
    children: [
      { id: "settings-overview", label: "Visão geral", href: "/settings" },
      { id: "settings-company", label: "Empresa", href: "/settings/company" },
      { id: "settings-branches", label: "Filiais", href: "/settings/branches" },
      { id: "settings-fiscal", label: "Fiscal", href: "/settings/fiscal" },
      { id: "settings-pdv", label: "PDV", href: "/settings/pdv" },
      { id: "settings-cash", label: "Caixa", href: "/settings/cash" },
      { id: "settings-printing", label: "Impressão", href: "/settings/printing" },
      { id: "settings-stock", label: "Estoque", href: "/settings/stock" },
      { id: "settings-sales", label: "Vendas", href: "/settings/sales" },
      { id: "settings-finance", label: "Financeiro", href: "/settings/finance" },
      { id: "settings-users-permissions", label: "Usuários e permissões", href: "/settings/users-permissions" },
      { id: "settings-integrations", label: "Integrações", href: "/settings/integrations" },
      { id: "settings-audit", label: "Auditoria", href: "/settings/audit" }
    ]
  },
  {
    id: "ajuda",
    group: "sistema",
    label: "Ajuda",
    icon: HelpCircle,
    type: "submenu",
    children: [
      {
        id: "ajuda-base-conhecimento",
        label: "Base de conhecimento",
        comingSoon: true,
        comingSoonDescription: "A central de artigos e manuais operacionais do HBVisionX está em construção."
      },
      {
        id: "ajuda-tutoriais",
        label: "Tutoriais em vídeo",
        comingSoon: true,
        comingSoonDescription: "Os vídeos explicativos de onboarding e rotinas diárias serão publicados em breve."
      },
      {
        id: "ajuda-suporte",
        label: "Suporte e chamados",
        comingSoon: true,
        comingSoonDescription: "O canal de atendimento integrado via ticket e chat corporativo está em desenvolvimento."
      },
      {
        id: "ajuda-sobre",
        label: "Sobre o sistema",
        comingSoon: true,
        comingSoonDescription: "HBVisionX Enterprise Cloud Edition — Gestão Especializada para Redes de Óticas."
      },
      {
        id: "ajuda-versao",
        label: "Versão e notas de atualização",
        comingSoon: true,
        comingSoonDescription: "Release atual: v2.1.0-enterprise. O changelog completo estará disponível nesta seção."
      }
    ]
  }
];

// Mapeamento Canônico de Permissões Enterprise (153 Permissões do Sistema)
// Cada item ou submenu da sidebar é estritamente controlado pelo catálogo canônico.
const SIDEBAR_PERMISSIONS: Record<string, string | string[]> = {
  // === 1. Dashboard ===
  "dashboard": "dashboard.view",
  "dashboard-visao-geral": "dashboard.view",
  "dashboard-indicadores": "dashboard.view",
  "dashboard-agenda": "dashboard.view",
  "dashboard-pedidos-pendentes": "dashboard.view",
  "dashboard-alertas": "dashboard.view",
  "dashboard-resumo-financeiro": ["dashboard.view", "finance.dashboard.view"],

  // === 2. Cadastros ===
  "cadastros": ["customers.view", "products.view", "suppliers.view", "doctors.view", "laboratories.view", "admin.users.view"],
  
  // Cadastros -> Clientes
  "cadastros-clientes": "customers.view",
  "cadastros-clientes-lista": "customers.view",
  "cadastros-convenios": ["customers.agreements.view", "customers.view"],
  "cadastros-empresas-conveniadas": ["customers.agreements.view", "customers.view"],
  "cadastros-dependentes": "customers.view",
  "cadastros-grupos-clientes": ["customers.groups.view", "customers.view"],
  "cadastros-clientes-tags": ["customers.tags.manage", "customers.view"],
  "cadastros-clientes-origens": "customers.view",
  "cadastros-clientes-profissoes": "customers.view",
  "cadastros-clientes-condicoes-pagamento": "customers.view",
  "cadastros-clientes-tabelas-desconto": ["pricing.tables.view", "customers.view"],
  "cadastros-clientes-limites-credito": ["customers.credit_limit.edit", "customers.view"],
  "cadastros-clientes-aniversariantes": ["dashboard.widget.birthdays.view", "customers.view"],
  "cadastros-clientes-lgpd": ["customers.sensitive_data.view", "customers.view"],
  "cadastros-clientes-bloqueios": ["customers.block", "customers.view"],

  // Cadastros -> Outros
  "cadastros-fornecedores": "suppliers.view",
  "cadastros-medicos": "doctors.view",
  "cadastros-laboratorios": "laboratories.view",
  "cadastros-usuarios": "admin.users.view",
  "cadastros-cargos": "admin.groups.view",
  "cadastros-empresas": "admin.company.manage",
  "cadastros-filiais": "admin.branches.manage",

  // Cadastros -> Produtos
  "cadastros-produtos": "products.view",
  "cadastros-produtos-lista": "products.view",
  "cadastros-tabela-desconto": "pricing.tables.view",
  "cadastros-categorias": ["products.categories.manage", "products.view"],
  "cadastros-marcas": ["products.categories.manage", "products.view"],
  "cadastros-colecoes": ["products.categories.manage", "products.view"],
  "cadastros-tabelas-preco": "pricing.tables.view",
  "cadastros-servicos": "products.view",
  "cadastros-variacoes-produto": "products.view",
  "cadastros-armacoes": ["products.frames.view", "products.view"],
  "cadastros-lentes": ["products.lenses.view", "products.view"],
  "cadastros-tratamentos": ["products.lenses.view", "products.view"],
  "cadastros-materiais": ["products.frames.view", "products.view"],
  "cadastros-cores": ["products.frames.view", "products.view"],
  "cadastros-tipos-lentes": ["products.lenses.view", "products.view"],

  // === 3. Comercial ===
  "comercial": ["sales.view", "sales.create", "quotes.view", "os.view", "cash.access"],
  "comercial-balcao": ["sales.create", "sales.view"],
  "comercial-ordens-servico": "os.view",
  "comercial-os-todas": "os.view",
  "comercial-os-kanban": "os.view",
  "comercial-os-tv": "os.view",
  "comercial-pdv": ["sales.create", "cash.access"],
  "comercial-orcamentos": "quotes.view",
  "comercial-caixa-gestao": "cash.access",
  "comercial-vendas-submenu": "sales.view",
  "comercial-vendas-manutencao": "sales.view",
  "comercial-vendas-relatorios": "reports.sales.view",
  "comercial-vendas-por-periodo": "reports.sales.view",
  "comercial-vendas-por-cliente": "reports.sales.view",
  "comercial-vendas-por-vendedor": "reports.sales.view",
  "comercial-trocas-devolucoes": "returns.view",
  "comercial-comissoes": "commissions.view",
  "comercial-metas-vendedores": "sales.goals.view",
  "comercial-convenios": ["customers.agreements.view", "customers.view"],
  "comercial-vale-presente": "sales.view",
  "crm-clv-fidelizacao": "customers.view",
  "comercial-pricing": "pricing.manage",

  // === 4. Óptica ===
  "optica": ["os.view", "customers.view"],
  "optica-receitas": ["os.view", "customers.view"],
  "optica-historico-receitas": ["os.view", "customers.view"],
  "optica-medidas-cliente": ["os.view", "customers.view"],
  "optica-simulacao-lentes": ["os.view", "products.lenses.view", "products.view"],
  "optica-adaptacao-lentes": ["os.view", "customers.view"],
  "optica-garantias": "returns.view",
  "optica-retornos": ["customers.appointments.view", "customers.view"],

  // === 5. Ordens e Laboratório ===
  "ordens-laboratorio": "os.view",
  "ordens-os": "os.view",
  "ordens-itens": "os.view",
  "ordens-pedidos-lab": ["os.lab.manage", "os.view"],
  "ordens-acompanhamento": "os.view",
  "ordens-status": "os.view",
  "ordens-fila": "os.view",
  "ordens-remessas": "os.view",
  "ordens-conferencia": ["os.inspection.execute", "os.view"],
  "ordens-entregas": ["os.deliver", "os.view"],

  // === 6. Estoque ===
  "estoque": "stock.view",
  "estoque-geral": "stock.view",
  "estoque-filial": "stock.view",
  "estoque-movimentacoes": "stock.view",
  "estoque-ajustes": ["stock.adjustment.create", "stock.view"],
  "estoque-transferencias": ["stock.transfer.create", "stock.view"],
  "estoque-reservas": "stock.view",
  "estoque-inventarios": "stock.inventory.view",
  "estoque-condicional": "stock.view",
  "estoque-consignacao": "stock.view",
  "estoque-minimo": ["stock.alerts.view", "stock.view"],
  "estoque-parados": ["stock.alerts.view", "stock.view"],
  "estoque-giro": ["reports.stock.view", "stock.view"],
  "estoque-alertas": "stock.alerts.view",
  "estoque-auditoria": ["stock.inventory.view", "admin.audit.view"],

  // === 7. Compras ===
  "compras": "purchases.view",
  "compras-pedido": "purchases.view",
  "compras-entrada": "purchases.view",
  "compras-importacao-xml": ["purchases.nfe.import", "purchases.view"],
  "compras-conferencia": ["purchases.reconciliation.manage", "purchases.view"],
  "compras-devolucao": "purchases.view",
  "compras-historico": "purchases.view",

  // === 8. Financeiro ===
  "financeiro": "finance.dashboard.view",
  "financeiro-caixa": ["finance.dashboard.view", "cash.access"],
  "financeiro-mensalidades": "finance.receivables.view",
  "financeiro-contas-receber-submenu": "finance.receivables.view",
  "financeiro-contas-receber": "finance.receivables.view",
  "financeiro-contas-receber-manutencao": "finance.receivables.view",
  "financeiro-contas-receber-relatorios": "reports.financial.view",
  "financeiro-contas-pagar-submenu": "finance.payables.view",
  "financeiro-contas-pagar": "finance.payables.view",
  "financeiro-contas-pagar-manutencao": "finance.payables.view",
  "financeiro-contas-pagar-relatorios": "reports.financial.view",
  "financeiro-fluxo-caixa": "finance.cashflow.view",
  "financeiro-plano-contas": "finance.dashboard.view",
  "financeiro-centro-custos": "finance.dashboard.view",
  "financeiro-conciliacao": "finance.reconciliation.manage",
  "financeiro-dre": "finance.dre.view",
  "financeiro-orcamento": "finance.dashboard.view",
  "financeiro-forecast": "finance.dashboard.view",
  "financeiro-tesouraria": "finance.cashflow.view",
  "financeiro-cobranca": "finance.receivables.renegotiate",

  // === 9. Fiscal ===
  "fiscal": ["fiscal.documents.view", "fiscal.settings.manage"],
  "fiscal-configuracao": "fiscal.settings.manage",
  "fiscal-natureza": "fiscal.settings.manage",
  "fiscal-cfop": "fiscal.settings.manage",
  "fiscal-ncm": "fiscal.settings.manage",
  "fiscal-regras": "fiscal.settings.manage",
  "fiscal-nfce": "fiscal.documents.view",
  "fiscal-nfe": "fiscal.documents.view",
  "fiscal-cancelamentos": "fiscal.document.cancel",
  "fiscal-carta-correcao": "fiscal.document.cce",
  "fiscal-inutilizacao": "fiscal.inutilization.manage",
  "fiscal-xml-emitidos": "fiscal.xml.download",
  "fiscal-xml-recebidos": "fiscal.xml.download",
  "fiscal-certificado": "fiscal.settings.manage",

  // === 10. CRM / Pós-venda ===
  "crm-pos-venda": "customers.view",
  "crm-carteira": "customers.view",
  "crm-historico": "customers.view",
  "crm-campanhas": "customers.view",
  "crm-lembretes": ["customers.appointments.view", "customers.view"],
  "crm-aniversariantes": ["dashboard.widget.birthdays.view", "customers.view"],
  "crm-fidelidade": "customers.view",
  "crm-indicacoes": "customers.view",
  "crm-pesquisa": "customers.view",

  // === 11. Relatórios ===
  "relatorios": ["reports.sales.view", "reports.financial.view", "reports.stock.view", "reports.os.view", "reports.profit.view", "reports.commissions.view", "fiscal.documents.view"],
  
  // Relatórios -> Gestão & BI
  "relatorios-executivos-submenu": ["reports.sales.view", "reports.profit.view", "dashboard.view"],
  "relatorios-executivos-bi": ["reports.sales.view", "reports.profit.view"],
  "relatorios-executivos-filiais": ["reports.sales.view", "admin.branches.manage"],
  "relatorios-metas": ["reports.sales.view", "goals.view"],

  // Relatórios -> Vendas & Comercial
  "relatorios-comerciais-submenu": "reports.sales.view",
  "relatorios-comerciais": "reports.sales.view",
  "relatorios-vendas-produtos": "reports.sales.view",
  "relatorios-vendas-marcas": "reports.sales.view",
  "relatorios-orcamentos": "sales.view",
  "relatorios-pdv-caixa": ["sales.view", "cash.view"],
  "relatorios-comissoes": ["reports.commissions.view", "reports.sales.view"],

  // Relatórios -> Clientes & CRM
  "relatorios-clientes-submenu": ["reports.sales.view", "customers.view"],
  "relatorios-clientes": ["reports.sales.view", "customers.view"],
  "relatorios-clientes-clv": ["reports.sales.view", "customers.view"],
  "relatorios-clientes-sem-compra": ["reports.sales.view", "customers.view"],
  "relatorios-convenios": ["customers.agreements.view", "customers.view"],

  // Relatórios -> Estoque & Suprimentos
  "relatorios-estoque-submenu": "reports.stock.view",
  "relatorios-estoque": "reports.stock.view",
  "relatorios-estoque-giro": "reports.stock.view",
  "relatorios-kardex": ["reports.stock.view", "stock.kardex.view"],
  "relatorios-compras-fornecedores": ["suppliers.view", "reports.stock.view"],
  "relatorios-inventario": ["stock.inventory.manage", "reports.stock.view"],

  // Relatórios -> Laboratório & OS
  "relatorios-opticos-submenu": ["reports.os.view", "laboratory.view"],
  "relatorios-opticos-os": ["reports.os.view", "laboratory.view"],
  "relatorios-opticos-sla": ["reports.os.view", "laboratory.view"],
  "relatorios-opticos-refacoes": ["reports.os.view", "laboratory.view"],
  "relatorios-opticos-lentes": ["reports.os.view", "products.lenses.view"],

  // Relatórios -> Financeiro & DRE
  "relatorios-financeiros-submenu": "reports.financial.view",
  "relatorios-financeiros": "reports.financial.view",
  "relatorios-receber": ["reports.financial.view", "finance.receivables.view"],
  "relatorios-pagar": ["reports.financial.view", "finance.payables.view"],
  "relatorios-fluxo-caixa": ["reports.financial.view", "finance.cashflow.view"],
  "relatorios-dre": ["reports.financial.view", "reports.profit.view"],
  "relatorios-conciliacao": ["reports.financial.view", "cash.view"],

  // Relatórios -> Fiscal & Auditoria (Central 7: Auditoria & Governança)
  "relatorios-governanca-submenu": ["admin.audit.view", "admin.permissions.view", "products.view"],
  "relatorios-auditoria-seguranca": "admin.audit.view",
  "relatorios-permissoes-enterprise": "admin.permissions.view",
  "relatorios-qualidade-catalogo": "products.view",
  "relatorios-qualidade-dados": "admin.audit.view",
  "relatorios-integridade-tecnica": "admin.access",
  "relatorios-excecoes-radar": "admin.audit.view",

  // === 12. E-commerce ===
  "ecommerce": ["products.view", "sales.view"],
  "ecommerce-catalogo": "products.view",
  "ecommerce-produtos-publicados": "products.view",
  "ecommerce-pedidos-online": "sales.view",
  "ecommerce-estoque-site": "stock.view",
  "ecommerce-sincronizacao": "admin.integrations.manage",
  "ecommerce-cupons": "sales.view",
  "ecommerce-clientes-online": "customers.view",

  // === 13. Administração ===
  "administracao": "admin.access",
  "admin-usuarios-perfis": "admin.users.view",
  "admin-perfis": "admin.groups.view",
  "admin-permissoes": "admin.permissions.view",
  "admin-auditoria": "admin.audit.view",
  "admin-politicas-seguranca": "admin.access",
  "admin-sessoes": "admin.access",
  "admin-logs": "admin.audit.view",
  "admin-configuracoes": "admin.company.manage",
  "admin-integracoes": "admin.integrations.manage",
  "admin-webhooks": "admin.integrations.manage",
  "admin-api-keys": "admin.integrations.manage",
  "admin-backup": "admin.backup.manage",
  "admin-migracoes": "admin.access",
  "admin-monitoramento": "admin.access",

  // === 14. Configurações Gerais ===
  "configuracoes": ["admin.access", "admin.company.manage", "fiscal.settings.manage"],
  "settings-overview": "admin.access",
  "settings-company": "admin.company.manage",
  "settings-branches": "admin.branches.manage",
  "settings-fiscal": "fiscal.settings.manage",
  "settings-pdv": "admin.access",
  "settings-cash": "cash.access",
  "settings-printing": "admin.access",
  "settings-stock": "stock.view",
  "settings-sales": "sales.view",
  "settings-finance": "finance.dashboard.view",
  "settings-users-permissions": "admin.users.view",
  "settings-integrations": "admin.integrations.manage",
  "settings-audit": "admin.audit.view",

  // === 15. PDV Dedicado ===
  "pdv-nfce": ["fiscal.documents.view", "sales.create"],
  "pdv-balcao": "sales.create",
  "pdv-caixa": "cash.access",
  "pdv-orcamentos": "quotes.view",
  "pdv-pedidos": "sales.view",
  "pdv-historico": "sales.view"
};

const PDV_SIDEBAR_ITEMS: SidebarItemWithGroup[] = [
  {
    id: "pdv-nfce",
    group: "principal",
    label: "NFC-e",
    icon: FileText,
    type: "page",
    href: "/pdv/nfce"
  },
  {
    id: "pdv-balcao",
    group: "principal",
    label: "Balcão",
    icon: ShoppingCart,
    type: "page",
    href: "/pdv/balcao"
  },
  {
    id: "pdv-caixa",
    group: "operacao",
    label: "Caixa",
    icon: DollarSign,
    type: "page",
    href: "/pdv/nfce"
  },
  {
    id: "pdv-orcamentos",
    group: "operacao",
    label: "Orçamentos",
    icon: FileText,
    type: "page",
    href: "/pdv/orcamentos"
  },
  {
    id: "pdv-pedidos",
    group: "operacao",
    label: "Pedidos",
    icon: PackagePlus,
    type: "page",
    href: "/pdv/pedidos"
  },
  {
    id: "pdv-historico",
    group: "sistema",
    label: "Histórico",
    icon: BarChart3,
    type: "page",
    href: "/pdv/historico"
  }
];

function isActivePath(pathname: string, href?: string) {
  if (!href) return false;
  if (href === "/dashboard") return pathname === "/dashboard";
  return pathname === href || pathname.startsWith(`${href}/`);
}

function Submenu({
  isOpen,
  activeHref,
  items,
  onComingSoonClick
}: {
  isOpen: boolean;
  activeHref: string;
  items: SidebarChild[];
  onComingSoonClick: (item: { title: string; description?: string }) => void;
}) {
  const [openNested, setOpenNested] = useState<string | null>(null);

  useEffect(() => {
    const activeChild = items.find(
      (child) =>
        (child.type ?? "page") === "submenu" &&
        child.children?.some((nested) => nested.href && isActivePath(activeHref, nested.href))
    );
    if (activeChild) {
      setOpenNested(activeChild.id);
    }
  }, [activeHref, items]);

  return (
    <div
      className={cn(
        "overflow-hidden transition-[max-height] duration-300 ease-out",
        isOpen ? "max-h-[1400px]" : "max-h-0"
      )}
    >
      <ul className="m-0 list-none py-1.5 pl-4 space-y-0.5">
        {items.map((child) => {
          const isSubmenu = (child.type ?? "page") === "submenu";
          const href = child.href ?? "";
          const active = !isSubmenu && href ? isActivePath(activeHref, href) : false;
          const commonClassName = cn(
            "flex h-9 items-center justify-between gap-3 rounded-lg px-3.5 text-[13px] transition-colors duration-150 outline-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-[#0b1220]",
            active
              ? "bg-orange-500/10 text-orange-200 font-medium border-l border-orange-400/40 shadow-[inset_0_0_10px_rgba(255,140,0,0.08)]"
              : "text-zinc-400 hover:bg-white/5 hover:text-zinc-100",
            child.comingSoon ? "opacity-60" : ""
          );
          return (
            <li key={child.id}>
              {isSubmenu ? (
                <>
                  <button
                    type="button"
                    onClick={() => setOpenNested((prev) => (prev === child.id ? null : child.id))}
                    className={cn(commonClassName, openNested === child.id ? "bg-white/5 text-zinc-100" : "")}
                  >
                    <span className="truncate">{child.label}</span>
                    <ChevronDown className={cn("h-4 w-4 shrink-0 transition-transform duration-200", openNested === child.id && "rotate-180")} />
                  </button>
                  {child.children ? (
                    <div
                      className={cn(
                        "overflow-hidden transition-[max-height] duration-300 ease-out",
                        openNested === child.id ? "max-h-[600px]" : "max-h-0"
                      )}
                    >
                      <ul className="m-0 list-none py-1 pl-3 space-y-0.5">
                        {child.children.map((nested) => {
                          const nestedHref = nested.href ?? "";
                          const nestedActive = nestedHref ? isActivePath(activeHref, nestedHref) : false;
                          const nestedClass = cn(
                            "flex h-9 items-center justify-between gap-3 rounded-lg px-3.5 text-[13px] transition-colors duration-150 outline-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-[#0b1220]",
                            nestedActive
                              ? "bg-orange-500/10 text-orange-200 font-medium border-l border-orange-400/40 shadow-[inset_0_0_10px_rgba(255,140,0,0.08)]"
                              : "text-zinc-400 hover:bg-white/5 hover:text-zinc-100",
                            nested.comingSoon ? "opacity-60" : ""
                          );

                          return (
                            <li key={nested.id}>
                              {nested.comingSoon ? (
                                <button
                                  type="button"
                                  onClick={() =>
                                    onComingSoonClick({
                                      title: nested.label,
                                      description: nested.comingSoonDescription
                                    })
                                  }
                                  className={nestedClass}
                                >
                                  <span className="truncate">{nested.label}</span>
                                  <span className="shrink-0">
                                    <Badge variant="secondary" className="bg-white/5 text-zinc-300 ring-1 ring-white/10">
                                      Em breve
                                    </Badge>
                                  </span>
                                </button>
                              ) : (
                                <Link href={nestedHref || "#"} className={nestedClass}>
                                  <span className="truncate">{nested.label}</span>
                                </Link>
                              )}
                            </li>
                          );
                        })}
                      </ul>
                    </div>
                  ) : null}
                </>
              ) : child.comingSoon ? (
                <button
                  type="button"
                  onClick={() =>
                    onComingSoonClick({
                      title: child.label,
                      description: child.comingSoonDescription
                    })
                  }
                  className={commonClassName}
                >
                  <span className="truncate">{child.label}</span>
                  <span className="shrink-0">
                    <Badge variant="secondary" className="bg-white/5 text-zinc-300 ring-1 ring-white/10">
                      Em breve
                    </Badge>
                  </span>
                </button>
              ) : (
                <Link
                  href={href}
                  target={child.openInNewTab ? "_blank" : undefined}
                  rel={child.openInNewTab ? "noreferrer" : undefined}
                  className={commonClassName}
                >
                  <span className="truncate">{child.label}</span>
                </Link>
              )}
            </li>
          );
        })}
      </ul>
    </div>
  );
}

export function Sidebar() {
  const pathname = usePathname();
  const { isMobileSidebarOpen, closeMobileSidebar, isSidebarCollapsed, toggleSidebarCollapsed } = useLayout();
  const { can, isLoaded } = usePermissions();
  const [openSubmenu, setOpenSubmenu] = useState<string | null>(null);
  const [comingSoonModal, setComingSoonModal] = useState<{ title: string; description?: string } | null>(null);

  const handlePageClick = () => {
    setOpenSubmenu(null);
  };

  const handleSubmenuToggle = (id: string) => {
    setOpenSubmenu((prev) => (prev === id ? null : id));
  };

  const safePathname = pathname ?? "";
  const isPdv = safePathname.startsWith("/pdv");
  const baseItems: SidebarItemWithGroup[] = isPdv ? PDV_SIDEBAR_ITEMS : SIDEBAR_ITEMS;

  useEffect(() => {
    const activeParent = baseItems.find(item => 
      item.type === "submenu" && item.children?.some(child => {
        if (child.href && isActivePath(safePathname, child.href)) return true;
        if (child.children?.some(nested => nested.href && isActivePath(safePathname, nested.href))) return true;
        return false;
      })
    );
    if (activeParent) {
      setOpenSubmenu(activeParent.id);
    }
  }, [safePathname, baseItems]);

  // Sidebar Permission-Aware: Verificação canônica com suporte a permissão única ou múltipla
  const hasPermissionForItem = (itemId: string): boolean => {
    if (!isLoaded) return false;
    const permConfig = SIDEBAR_PERMISSIONS[itemId];
    if (!permConfig) return true; // Itens livres sem restrição explícita (ex: Ajuda)
    if (Array.isArray(permConfig)) {
      return permConfig.some((code) => can(code));
    }
    return can(permConfig);
  };

  const filterChild = (child: SidebarChild): SidebarChild | null => {
    if (child.children && child.children.length > 0) {
      const visibleNested = child.children.map(filterChild).filter((c): c is SidebarChild => c !== null);
      if (visibleNested.length > 0) {
        if (hasPermissionForItem(child.id)) {
          return { ...child, children: visibleNested };
        }
        return null;
      }
      // Se tinha filhos mas nenhum está autorizado, oculta o nó
      return null;
    }
    return hasPermissionForItem(child.id) ? child : null;
  };

  const filterItem = (item: SidebarItemWithGroup): SidebarItemWithGroup | null => {
    if (item.children && item.children.length > 0) {
      const visibleChildren = item.children.map(filterChild).filter((c): c is SidebarChild => c !== null);
      if (visibleChildren.length > 0) {
        if (hasPermissionForItem(item.id)) {
          return { ...item, children: visibleChildren };
        }
        return null;
      }
      // Se tinha filhos mas nenhum está autorizado, oculta o nó pai inteiro
      return null;
    }
    return hasPermissionForItem(item.id) ? item : null;
  };

  const itemsToRender: SidebarItemWithGroup[] = isLoaded
    ? baseItems.map(filterItem).filter((i): i is SidebarItemWithGroup => i !== null)
    : [];

  const sidebarStyle: React.CSSProperties = {};

  return (
    <>
      <Dialog open={Boolean(comingSoonModal)} onOpenChange={(open) => (!open ? setComingSoonModal(null) : null)}>
        <DialogContent className="max-w-[520px]">
          <DialogHeader>
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0">
                <DialogTitle className="truncate">{comingSoonModal?.title ?? ""}</DialogTitle>
                <div className="mt-2">
                  <Badge variant="secondary" className="bg-orange-500/10 text-orange-700 dark:text-orange-200 ring-1 ring-orange-400/30">
                    Em desenvolvimento
                  </Badge>
                </div>
              </div>
            </div>
            <DialogDescription className="mt-3">
              {comingSoonModal?.description ?? "Este módulo está em desenvolvimento e será liberado em breve."}
            </DialogDescription>
          </DialogHeader>
        </DialogContent>
      </Dialog>

      {/* Sidebar desktop — escura premium nos dois temas */}
      <aside
        className={cn(
          "hidden md:flex md:flex-col md:fixed md:inset-y-0 md:left-0 md:z-30",
          "sidebar-dark-panel w-[var(--sidebar-width)]",
          "bg-gradient-to-b from-[#0b1220] via-[#0a111d] to-[#070c15] text-sidebar-foreground border-r border-white/[0.06]"
        )}
        style={sidebarStyle}
      >
      <header className="flex shrink-0 h-[68px] items-center border-b border-sidebar-border px-4">
        <div className={cn("flex items-center gap-3 flex-1", isSidebarCollapsed ? "justify-center" : "justify-start")}>
          <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-md">
            <span className="text-base font-bold">HB</span>
          </div>
          {!isSidebarCollapsed && (
            <div className="flex flex-col min-w-0">
              <span className="text-[15px] font-semibold tracking-tight text-sidebar-foreground">HBVisionX</span>
              {isPdv ? (
                <span className="mt-1 inline-flex w-fit rounded-full bg-orange-500/10 px-2 py-0.5 text-[10px] font-semibold text-orange-200 ring-1 ring-orange-400/30">
                  PDV
                </span>
              ) : (
                <span className="text-[11px] text-sidebar-muted">Retaguarda</span>
              )}
            </div>
          )}
        </div>
      </header>

      <div className="min-h-0 flex-1 overflow-y-auto sidebar-scroll py-5 px-3">
        {!isLoaded ? (
          <div className="space-y-4 px-2 py-1 animate-pulse">
            <div className="h-3 w-16 bg-white/10 rounded mb-4" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-3 w-20 bg-white/10 rounded my-4" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-3 w-24 bg-white/10 rounded my-4" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
            <div className="h-10 w-full bg-white/5 rounded-lg mb-2" />
          </div>
        ) : (
          (() => {
            const grouped = itemsToRender.reduce<Record<string, SidebarItemWithGroup[]>>((acc, item: SidebarItemWithGroup) => {
              const g = item.group ?? "sistema";
              if (!acc[g]) acc[g] = [];
              acc[g].push(item);
              return acc;
            }, {});
            const order = ["principal", "operacao", "optica", "financeiro", "relacionamento", "sistema"];
            return order.map((gKey) => {
              const items = grouped[gKey];
              if (!items?.length) return null;
              const label = SIDEBAR_GROUPS[gKey];
              return (
                <div key={gKey} className="mb-6 first:mt-0">
                  {!isSidebarCollapsed && label && (
                    <p className="mb-2 mt-1 px-3.5 text-[10px] font-semibold uppercase tracking-[0.14em] text-zinc-500/90">
                      {label}
                    </p>
                  )}
                <ul className="m-0 list-none p-0 space-y-0.5">
                  {items.map((item: SidebarItemWithGroup) => (
                    <li key={item.id}>
                      {item.type === "page" ? (
                        <Link
                          href={item.href ?? "#"}
                          onClick={handlePageClick}
                          className={cn(
                            "group relative flex h-11 w-full items-center gap-3 rounded-lg px-3.5 text-[14px] transition-all duration-200 outline-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-[#0b1220]",
                            isActivePath(safePathname, item.href)
                              ? "sidebar-item-active text-orange-100 font-semibold bg-[rgba(249,115,22,0.08)] shadow-[inset_0_0_0_1px_rgba(249,115,22,0.16)] before:absolute before:left-0 before:top-2 before:bottom-2 before:w-[3px] before:rounded-full before:bg-[#f97316]"
                              : "text-zinc-300 hover:bg-white/[0.06] hover:text-zinc-100",
                            isSidebarCollapsed && "justify-center px-0"
                          )}
                        >
                          <item.icon className="h-[18px] w-[18px] shrink-0 opacity-75 transition-opacity duration-150 group-hover:opacity-100 group-[.sidebar-item-active]:opacity-100" />
                          {!isSidebarCollapsed && <span>{item.label}</span>}
                        </Link>
                      ) : (
                        <>
                          <button
                            type="button"
                            className={cn(
                              "group relative flex h-11 w-full items-center gap-3 rounded-lg px-3.5 text-[14px] transition-all duration-200 w-full outline-none focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-[#0b1220]",
                              openSubmenu === item.id
                                ? "sidebar-item-active text-orange-100 font-semibold bg-[rgba(249,115,22,0.08)] shadow-[inset_0_0_0_1px_rgba(249,115,22,0.16)] before:absolute before:left-0 before:top-2 before:bottom-2 before:w-[3px] before:rounded-full before:bg-[#f97316]"
                                : "text-zinc-300 hover:bg-white/[0.06] hover:text-zinc-100",
                              isSidebarCollapsed && "justify-center px-0"
                            )}
                            onClick={() => handleSubmenuToggle(item.id)}
                          >
                            <item.icon className="h-[18px] w-[18px] shrink-0 opacity-75 transition-opacity duration-150 group-hover:opacity-100 group-[.sidebar-item-active]:opacity-100" />
                            {!isSidebarCollapsed && (
                              <>
                                <span className="flex-1 text-left">{item.label}</span>
                                <ChevronDown className={cn("h-4 w-4 shrink-0 transition-transform duration-200", openSubmenu === item.id && "rotate-180")} />
                              </>
                            )}
                          </button>
                          {item.children && !isSidebarCollapsed && (
                            <Submenu
                              isOpen={openSubmenu === item.id}
                              activeHref={safePathname}
                              items={item.children}
                              onComingSoonClick={(i) => setComingSoonModal(i)}
                            />
                          )}
                        </>
                      )}
                    </li>
                  ))}
                </ul>
              </div>
            );
          });
        })())}
      </div>

      {/* Footer premium */}
      <footer className="mt-auto shrink-0 border-t border-sidebar-border p-4 space-y-3">
        {!isSidebarCollapsed && (
          <>
            <Link
              href="/upgrade-plano"
              className="flex w-full items-center justify-center gap-2 rounded-xl bg-primary px-4 py-2.5 text-[13px] font-semibold text-primary-foreground shadow-md transition-all duration-200 hover:opacity-90 hover:shadow-lg"
            >
              <Sparkles className="h-4 w-4" />
              Upgrade plano
            </Link>
            <div className="flex flex-col items-center justify-center gap-1 pt-1">
              <div className="flex items-center gap-1.5 text-[11px] font-medium text-zinc-400">
                <span>HBVisionX</span>
                <span className="text-zinc-600">•</span>
                <span className="font-mono text-zinc-300">v{process.env.NEXT_PUBLIC_APP_VERSION || "0.0.1"}</span>
              </div>
              <p className="text-[10px] text-zinc-600">© {new Date().getFullYear()}</p>
            </div>
          </>
        )}
        <button
          type="button"
          onClick={(e) => { e.preventDefault(); toggleSidebarCollapsed(); }}
          className="flex h-9 w-full items-center justify-center rounded-lg border border-white/[0.08] bg-white/[0.04] text-zinc-400 hover:bg-white/[0.08] hover:text-zinc-200 transition-all duration-200"
          aria-label={isSidebarCollapsed ? "Expandir menu" : "Recolher menu"}
        >
          <ChevronDown className={cn("h-4 w-4 transition-transform rotate-90", isSidebarCollapsed && "-rotate-90")} />
        </button>
      </footer>
    </aside>

      {/* Sidebar mobile (drawer) */}
      <div
        className={cn(
          "md:hidden fixed inset-0 z-40",
          isMobileSidebarOpen ? "pointer-events-auto" : "pointer-events-none"
        )}
      >
        <div
          className={cn(
            "absolute inset-0 bg-black/40 transition-opacity",
            isMobileSidebarOpen ? "opacity-100" : "opacity-0"
          )}
          onClick={closeMobileSidebar}
        />
        <aside
          className={cn(
            "absolute inset-y-0 left-0 w-[280px] shadow-2xl transition-transform duration-300",
            "sidebar-dark-panel bg-gradient-to-b from-[#0b1220] via-[#0a111d] to-[#070c15] text-sidebar-foreground border-r border-white/[0.06]"
          )}
          style={{
            transform: isMobileSidebarOpen ? "translateX(0)" : "translateX(-100%)",
            ...sidebarStyle
          }}
        >
          <div className="flex h-full flex-col">
            <header className="flex h-[72px] items-center border-b border-sidebar-border px-5">
              <div className="flex items-center gap-3">
                <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-md">
                  <span className="text-base font-bold">HB</span>
                </div>
                <div className="flex flex-col">
                  <span className="text-base font-semibold text-sidebar-foreground">HBVisionX</span>
                  {isPdv ? (
                    <span className="mt-1 inline-flex w-fit rounded-full bg-orange-500/10 px-2 py-0.5 text-[10px] font-semibold text-orange-200 ring-1 ring-orange-400/30">
                      PDV
                    </span>
                  ) : (
                    <span className="text-xs text-sidebar-muted">Retaguarda</span>
                  )}
                </div>
              </div>
            </header>

            <div className="flex-1 overflow-y-auto sidebar-scroll">
              <ul className="m-0 list-none p-0 px-2">
                {itemsToRender.map((item: SidebarItemWithGroup) => (
                  <li key={item.id}>
                    {item.type === "page" ? (
                      <Link
                        href={item.href ?? "#"}
                        onClick={() => {
                          handlePageClick();
                          closeMobileSidebar();
                        }}
                        className={cn(
                          "group relative flex h-[50px] w-full items-center gap-3 rounded-xl px-3 text-[14px] transition-all duration-200",
                          isActivePath(safePathname, item.href)
                            ? "sidebar-item-active text-orange-100 font-semibold bg-[rgba(249,115,22,0.08)] shadow-[inset_0_0_0_1px_rgba(249,115,22,0.16)] before:absolute before:left-0 before:top-2 before:bottom-2 before:w-[3px] before:rounded-full before:bg-[#f97316]"
                            : "text-zinc-300 hover:bg-white/[0.06] hover:text-zinc-100"
                        )}
                      >
                        <div className="flex items-center gap-3">
                          <item.icon className="h-[19px] w-[20px] opacity-75 transition-opacity duration-150 group-hover:opacity-100 group-[.sidebar-item-active]:opacity-100" />
                          <p className="m-0">{item.label}</p>
                        </div>
                      </Link>
                    ) : (
                      <>
                        <button
                          type="button"
                          className={cn(
                            "group relative flex h-[50px] w-full items-center gap-3 rounded-xl px-3 text-[14px] transition-all duration-200",
                            openSubmenu === item.id
                              ? "sidebar-item-active text-orange-100 font-semibold bg-[rgba(249,115,22,0.08)] shadow-[inset_0_0_0_1px_rgba(249,115,22,0.16)] before:absolute before:left-0 before:top-2 before:bottom-2 before:w-[3px] before:rounded-full before:bg-[#f97316]"
                              : "text-zinc-300 hover:bg-white/[0.06] hover:text-zinc-100"
                          )}
                          onClick={() => handleSubmenuToggle(item.id)}
                        >
                          <div className="flex items-center gap-3 flex-1">
                            <item.icon className="h-[19px] w-[20px] opacity-75 transition-opacity duration-150 group-hover:opacity-100 group-[.sidebar-item-active]:opacity-100" />
                            <p className="m-0">{item.label}</p>
                            <ChevronDown
                              className={cn(
                                "ml-auto h-5 w-5 transition-transform duration-300",
                                openSubmenu === item.id ? "rotate-180" : ""
                              )}
                            />
                          </div>
                        </button>

                        {item.children && (
                          <Submenu
                            isOpen={openSubmenu === item.id}
                            activeHref={safePathname}
                            items={item.children}
                            onComingSoonClick={(i) => setComingSoonModal(i)}
                          />
                        )}
                      </>
                    )}
                  </li>
                ))}
              </ul>
            </div>

            <div className="p-4">
              <button
                type="button"
                onClick={closeMobileSidebar}
                className="w-full rounded-xl border border-white/[0.08] bg-white/[0.04] px-4 py-2 text-sm text-zinc-300 hover:bg-white/[0.08] hover:text-zinc-100 transition-all duration-200"
              >
                Fechar menu
              </button>
            </div>
          </div>
        </aside>
      </div>
    </>
  );
}

