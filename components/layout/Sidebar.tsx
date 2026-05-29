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
            comingSoon: true,
            comingSoonDescription: "Consulta e campanhas por data de aniversário será liberado em breve."
          },
          {
            id: "cadastros-clientes-lgpd",
            label: "LGPD",
            comingSoon: true,
            comingSoonDescription: "Consentimentos, logs e solicitações LGPD será liberado em breve."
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
          {
            id: "cadastros-tabela-desconto",
            label: "Tabela de desconto",
            href: "/cadastros/clientes/tabelas-desconto"
          },
          { id: "cadastros-categorias", label: "Categorias", href: "/cadastros/categorias" },
          { id: "cadastros-marcas", label: "Marcas", href: "/cadastros/marcas" },
          { id: "cadastros-colecoes", label: "Coleções", href: "/cadastros/colecoes" },
          { id: "cadastros-tabelas-preco", label: "Tabelas de preço", href: "/cadastros/tabelas-preco" },
          { id: "cadastros-servicos", label: "Serviços", href: "/cadastros/servicos" },
          { id: "cadastros-variacoes-produto", label: "Variações de produto", href: "/cadastros/variacoes-produto" },
          { id: "cadastros-armacoes", label: "Armações", href: "/cadastros/armacoes" },
          { id: "cadastros-lentes", label: "Lentes", href: "/cadastros/lentes" },
          { id: "cadastros-tratamentos", label: "Tratamentos", href: "/cadastros/tratamentos" },
          { id: "cadastros-materiais", label: "Materiais", href: "/cadastros/materiais" },
          { id: "cadastros-cores", label: "Cores", href: "/cadastros/cores" },
          { id: "cadastros-tipos-lentes", label: "Tipos de lentes", href: "/cadastros/tipos-lentes" }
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
      { id: "comercial-orcamentos", label: "Orçamentos", href: "/comercial/orcamentos" },
      { id: "comercial-pedidos", label: "Pedidos", href: "/comercial/pedidos" },
      { id: "comercial-pre-vendas", label: "Pré-vendas", href: "/comercial/pre-vendas" },
      { id: "comercial-vendas", label: "Vendas", href: "/comercial/vendas" },
      {
        id: "comercial-pdv-balcao",
        label: "Abrir Balcão (PDV)",
        href: "/pdv/balcao",
        openInNewTab: true
      },
      { id: "comercial-pdv", label: "PDV (ERP)", href: "/comercial/pdv" },
      { id: "comercial-trocas-devolucoes", label: "Trocas e devoluções", href: "/comercial/trocas-devolucoes" },
      { id: "comercial-comissoes", label: "Comissões", href: "/comercial/comissoes" },
      { id: "comercial-metas-vendedores", label: "Metas de vendedores", href: "/comercial/metas-vendedores" },
      { id: "comercial-convenios", label: "Convênios", href: "/comercial/convenios" },
      { id: "comercial-vale-presente", label: "Vale presente", href: "/comercial/vale-presente" }
    ]
  },
  {
    id: "optica",
    group: "optica",
    label: "Óptica",
    icon: Eye,
    type: "submenu",
    children: [
      { id: "optica-receitas", label: "Receitas oftalmológicas", href: "/optica/receitas" },
      { id: "optica-historico-receitas", label: "Histórico de receitas", href: "/optica/historico-receitas" },
      { id: "optica-medidas-cliente", label: "Medidas do cliente", href: "/optica/medidas-cliente" },
      { id: "optica-simulacao-lentes", label: "Simulação de lentes", href: "/optica/simulacao-lentes" },
      { id: "optica-adaptacao-lentes", label: "Adaptação de lentes", href: "/optica/adaptacao-lentes" },
      { id: "optica-garantias", label: "Garantias", href: "/optica/garantias" },
      { id: "optica-retornos", label: "Retornos", href: "/optica/retornos" }
    ]
  },
  {
    id: "ordens-laboratorio",
    group: "operacao",
    label: "Ordens e Laboratório",
    icon: FlaskConical,
    type: "submenu",
    children: [
      { id: "ordens-os", label: "Ordens de serviço", href: "/ordens-laboratorio/ordens-servico" },
      { id: "ordens-itens", label: "Itens da ordem", href: "/ordens-laboratorio/itens-ordem" },
      { id: "ordens-pedidos-lab", label: "Pedidos ao laboratório", href: "/ordens-laboratorio/pedidos-laboratorio" },
      { id: "ordens-acompanhamento", label: "Acompanhamento do laboratório", href: "/ordens-laboratorio/acompanhamento" },
      { id: "ordens-status", label: "Status de produção", href: "/ordens-laboratorio/status-producao" },
      { id: "ordens-fila", label: "Fila de montagem", href: "/ordens-laboratorio/fila-montagem" },
      { id: "ordens-remessas", label: "Remessas", href: "/ordens-laboratorio/remessas" },
      { id: "ordens-conferencia", label: "Conferência", href: "/ordens-laboratorio/conferencia" },
      { id: "ordens-entregas", label: "Entregas", href: "/ordens-laboratorio/entregas" }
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
        href: "/estoque/ajustes",
        comingSoon: true,
        comingSoonDescription: "Solicitação e aprovação de ajustes com motivo obrigatório e geração automática de movimentações após aprovação."
      },
      {
        id: "estoque-transferencias",
        label: "Transferências",
        href: "/estoque/transferencias",
        comingSoon: true,
        comingSoonDescription: "Transferências multi-filial com envio, recebimento parcial/total, divergência e rastreabilidade por movimentações."
      },
      {
        id: "estoque-reservas",
        label: "Reservas",
        href: "/estoque/reservas",
        comingSoon: true,
        comingSoonDescription: "Reservas reduzem o disponível (sem baixar físico), com validade, cancelamento e conversão em venda."
      },
      {
        id: "estoque-inventarios",
        label: "Inventário",
        href: "/estoque/inventarios",
        comingSoon: true,
        comingSoonDescription: "Fluxo de inventário por filial com contagem, divergências, aprovação e ajustes automáticos via movimentações."
      },
      {
        id: "estoque-condicional",
        label: "Condicional",
        href: "/estoque/condicional",
        comingSoon: true,
        comingSoonDescription: "Condicional para óticas: custódia temporária, vendas/devoluções parciais e movimentações automáticas por item."
      },
      {
        id: "estoque-consignacao",
        label: "Consignação",
        href: "/estoque/consignacao",
        comingSoon: true,
        comingSoonDescription: "Controle de consignação com buckets dedicados, venda/devolução e fechamento com acerto e histórico."
      },
      {
        id: "estoque-minimo",
        label: "Estoque mínimo",
        href: "/estoque/minimo",
        comingSoon: true,
        comingSoonDescription: "Regras por produto e filial para mínimo/ideal/ponto de reposição, com alertas e sugestão de compra."
      },
      {
        id: "estoque-parados",
        label: "Produtos parados",
        href: "/estoque/parados",
        comingSoon: true,
        comingSoonDescription: "Identifica itens sem venda por período, por filial, com custo parado e sugestões de ação (promoção/transferência)."
      },
      {
        id: "estoque-giro",
        label: "Giro de estoque",
        href: "/estoque/giro",
        comingSoon: true,
        comingSoonDescription: "Análises de giro por produto/categoria/filial, curva ABC e indicadores operacionais para reposição e promoções."
      },
      {
        id: "estoque-alertas",
        label: "Alertas",
        href: "/estoque/alertas",
        comingSoon: true,
        comingSoonDescription: "Central de alertas com severidade e status (mínimo, zerado, divergência, movimentação suspeita, etc.)."
      },
      {
        id: "estoque-auditoria",
        label: "Auditoria",
        href: "/estoque/auditoria",
        comingSoon: true,
        comingSoonDescription: "Auditoria avançada do estoque com antes/depois, aprovações, IP (quando disponível) e trilha por entidade."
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
      { id: "compras-entrada", label: "Entrada de mercadorias", href: "/compras/entrada-mercadorias" },
      { id: "compras-importacao-xml", label: "Importação XML", href: "/compras/importacao-xml" },
      { id: "compras-conferencia", label: "Conferência de nota", href: "/compras/conferencia-nota" },
      { id: "compras-devolucao", label: "Devolução ao fornecedor", href: "/compras/devolucao-fornecedor" },
      { id: "compras-historico", label: "Histórico de compras", href: "/compras/historico" }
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
      { id: "financeiro-contas-receber", label: "Contas a receber", href: "/financeiro/contas-receber" },
      { id: "financeiro-contas-pagar", label: "Contas a pagar", href: "/financeiro/contas-pagar" },
      { id: "financeiro-fluxo-caixa", label: "Fluxo de caixa", href: "/financeiro/fluxo-caixa" },
      { id: "financeiro-plano-contas", label: "Plano de contas", href: "/financeiro/plano-contas" },
      { id: "financeiro-centro-custos", label: "Centro de custos", href: "/financeiro/centro-custos" },
      { id: "financeiro-conciliacao", label: "Conciliação bancária", href: "/financeiro/conciliacao" },
      { id: "financeiro-dre", label: "DRE simplificado", href: "/financeiro/dre" }
    ]
  },
  {
    id: "fiscal",
    group: "financeiro",
    label: "Fiscal",
    icon: FileText,
    type: "submenu",
    children: [
      { id: "fiscal-configuracao", label: "Configuração fiscal", href: "/fiscal/configuracoes" },
      { id: "fiscal-natureza", label: "Natureza de operação", href: "/fiscal/natureza-operacao" },
      { id: "fiscal-cfop", label: "CFOP", href: "/fiscal/cfop" },
      { id: "fiscal-ncm", label: "NCM", href: "/fiscal/ncm" },
      { id: "fiscal-regras", label: "Regras tributárias", href: "/fiscal/regras-tributarias" },
      { id: "fiscal-nfce", label: "NFC-e", href: "/fiscal/nfce" },
      { id: "fiscal-nfe", label: "NF-e", href: "/fiscal/nfe" },
      { id: "fiscal-cancelamentos", label: "Cancelamentos", href: "/fiscal/cancelamentos" },
      { id: "fiscal-carta-correcao", label: "Carta de correção", href: "/fiscal/carta-correcao" },
      { id: "fiscal-inutilizacao", label: "Inutilização", href: "/fiscal/inutilizacao" },
      { id: "fiscal-xml-emitidos", label: "XML emitidos", href: "/fiscal/xml-emitidos" },
      { id: "fiscal-xml-recebidos", label: "XML recebidos", href: "/fiscal/xml-recebidos" },
      { id: "fiscal-certificado", label: "Certificado digital", href: "/fiscal/certificado-digital" }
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
      { id: "relatorios-comerciais", label: "Comerciais", href: "/relatorios/comercial" },
      { id: "relatorios-estoque", label: "Estoque", href: "/relatorios/estoque" },
      { id: "relatorios-opticos", label: "Ópticos", href: "/relatorios/optica" },
      { id: "relatorios-financeiros", label: "Financeiros", href: "/relatorios/financeiro" },
      { id: "relatorios-fiscais", label: "Fiscais", href: "/relatorios/fiscal" }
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
      { id: "admin-perfis", label: "Grupos de usuários", href: "/administracao/perfis" },
      { id: "admin-permissoes", label: "Permissões", href: "/administracao/permissoes" },
      { id: "admin-migracoes", label: "Migrações", href: "/administracao/migracoes" },
      { id: "admin-auditoria", label: "Auditoria", href: "/administracao/auditoria" },
      { id: "admin-politicas-seguranca", label: "Políticas de segurança", href: "/administracao/politicas-seguranca" },
      { id: "admin-sessoes", label: "Sessões", href: "/administracao/sessoes" },
      { id: "admin-logs", label: "Logs do sistema", href: "/administracao/logs" },
      { id: "admin-configuracoes", label: "Configurações gerais", href: "/administracao/configuracoes" },
      { id: "admin-integracoes", label: "Integrações", href: "/administracao/integracoes" },
      { id: "admin-webhooks", label: "Webhooks", href: "/administracao/webhooks" },
      { id: "admin-api-keys", label: "API Keys", href: "/administracao/api-keys" },
      { id: "admin-backup", label: "Backup", href: "/administracao/backup" },
      { id: "admin-monitoramento", label: "Monitoramento", href: "/administracao/monitoramento" },
      { id: "admin-usuarios-perfis", label: "Usuários", href: "/administracao/usuarios-perfis" }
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
      { id: "ajuda-base-conhecimento", label: "Base de conhecimento", href: "/ajuda/base-conhecimento" },
      { id: "ajuda-tutoriais", label: "Tutoriais", href: "/ajuda/tutoriais" },
      { id: "ajuda-suporte", label: "Suporte", href: "/ajuda/suporte" },
      { id: "ajuda-sobre", label: "Sobre o sistema", href: "/ajuda/sobre" },
      { id: "ajuda-versao", label: "Versão", href: "/ajuda/versao" }
    ]
  }
];

// Mapeamento de permissões para itens da sidebar
// Formato: module.action (backend usa resource=null)
const SIDEBAR_PERMISSIONS: Record<string, { module: string; action: string }> = {
  // Dashboard
  "dashboard-visao-geral": { module: "dashboard", action: "view" },
  "dashboard-indicadores": { module: "dashboard", action: "view" },
  "dashboard-agenda": { module: "dashboard", action: "view" },
  "dashboard-pedidos-pendentes": { module: "dashboard", action: "view" },
  "dashboard-alertas": { module: "dashboard", action: "view" },
  "dashboard-resumo-financeiro": { module: "dashboard", action: "view" },
  
  // Cadastros - Clientes
  "cadastros-clientes-lista": { module: "crm", action: "view" },
  "cadastros-convenios": { module: "crm", action: "view" },
  "cadastros-grupos-clientes": { module: "crm", action: "view" },
  "cadastros-clientes-tags": { module: "crm", action: "view" },
  "cadastros-clientes-origens": { module: "crm", action: "view" },
  "cadastros-clientes-profissoes": { module: "crm", action: "view" },
  "cadastros-clientes-condicoes-pagamento": { module: "crm", action: "view" },
  "cadastros-clientes-tabelas-desconto": { module: "crm", action: "view" },
  "cadastros-clientes-limites-credito": { module: "crm", action: "view" },
  "cadastros-clientes-bloqueios": { module: "crm", action: "view" },
  
  // Cadastros - Outros
  "cadastros-fornecedores": { module: "crm", action: "view" },
  "cadastros-medicos": { module: "crm", action: "view" },
  "cadastros-laboratorios": { module: "crm", action: "view" },
  "cadastros-usuarios": { module: "users", action: "view" },
  "cadastros-cargos": { module: "crm", action: "view" },
  "cadastros-empresas": { module: "settings", action: "view" },
  "cadastros-filiais": { module: "settings", action: "view" },
  
  // Cadastros - Produtos
  "cadastros-produtos-lista": { module: "stock", action: "view" },
  "cadastros-categorias": { module: "stock", action: "view" },
  "cadastros-marcas": { module: "stock", action: "view" },
  "cadastros-colecoes": { module: "stock", action: "view" },
  "cadastros-tabelas-preco": { module: "stock", action: "view" },
  "cadastros-servicos": { module: "stock", action: "view" },
  "cadastros-variacoes-produto": { module: "stock", action: "view" },
  "cadastros-armacoes": { module: "stock", action: "view" },
  "cadastros-lentes": { module: "stock", action: "view" },
  "cadastros-tratamentos": { module: "stock", action: "view" },
  "cadastros-materiais": { module: "stock", action: "view" },
  "cadastros-cores": { module: "stock", action: "view" },
  "cadastros-tipos-lentes": { module: "stock", action: "view" },
  
  // Comercial
  "comercial-orcamentos": { module: "sales", action: "view" },
  "comercial-pedidos": { module: "sales", action: "view" },
  "comercial-pre-vendas": { module: "sales", action: "view" },
  "comercial-vendas": { module: "sales", action: "view" },
  "comercial-pdv-balcao": { module: "sales", action: "view" },
  "comercial-pdv": { module: "sales", action: "view" },
  "comercial-trocas-devolucoes": { module: "sales", action: "view" },
  "comercial-comissoes": { module: "sales", action: "view" },
  "comercial-metas-vendedores": { module: "sales", action: "view" },
  "comercial-convenios": { module: "crm", action: "view" },
  "comercial-vale-presente": { module: "sales", action: "view" },
  
  // Óptica
  "optica-receitas": { module: "crm", action: "view" },
  "optica-historico-receitas": { module: "crm", action: "view" },
  "optica-medidas-cliente": { module: "crm", action: "view" },
  "optica-simulacao-lentes": { module: "crm", action: "view" },
  "optica-adaptacao-lentes": { module: "crm", action: "view" },
  "optica-garantias": { module: "crm", action: "view" },
  "optica-retornos": { module: "crm", action: "view" },
  
  // Ordens e Laboratório
  "ordens-os": { module: "crm", action: "view" },
  "ordens-itens": { module: "crm", action: "view" },
  "ordens-pedidos-lab": { module: "crm", action: "view" },
  "ordens-acompanhamento": { module: "crm", action: "view" },
  "ordens-status": { module: "crm", action: "view" },
  "ordens-fila": { module: "crm", action: "view" },
  "ordens-remessas": { module: "crm", action: "view" },
  "ordens-conferencia": { module: "crm", action: "view" },
  "ordens-entregas": { module: "crm", action: "view" },
  
  // Estoque
  "estoque-geral": { module: "stock", action: "view" },
  "estoque-filial": { module: "stock", action: "view" },
  "estoque-movimentacoes": { module: "stock", action: "view" },
  
  // Compras
  "compras-pedido": { module: "stock", action: "view" },
  "compras-entrada": { module: "stock", action: "view" },
  "compras-importacao-xml": { module: "fiscal", action: "view" },
  "compras-conferencia": { module: "fiscal", action: "view" },
  "compras-devolucao": { module: "stock", action: "view" },
  "compras-historico": { module: "stock", action: "view" },
  
  // Financeiro
  "financeiro-caixa": { module: "finance", action: "view" },
  "financeiro-mensalidades": { module: "finance", action: "view" },
  "financeiro-contas-receber": { module: "finance", action: "view" },
  "financeiro-contas-pagar": { module: "finance", action: "view" },
  "financeiro-fluxo-caixa": { module: "finance", action: "view" },
  "financeiro-plano-contas": { module: "finance", action: "view" },
  "financeiro-centro-custos": { module: "finance", action: "view" },
  "financeiro-conciliacao": { module: "finance", action: "view" },
  "financeiro-dre": { module: "finance", action: "view" },
  
  // Fiscal
  "fiscal-configuracao": { module: "fiscal", action: "view" },
  "fiscal-natureza": { module: "fiscal", action: "view" },
  "fiscal-cfop": { module: "fiscal", action: "view" },
  "fiscal-ncm": { module: "fiscal", action: "view" },
  "fiscal-regras": { module: "fiscal", action: "view" },
  "fiscal-nfce": { module: "fiscal", action: "view" },
  "fiscal-nfe": { module: "fiscal", action: "view" },
  "fiscal-cancelamentos": { module: "fiscal", action: "view" },
  "fiscal-carta-correcao": { module: "fiscal", action: "view" },
  "fiscal-inutilizacao": { module: "fiscal", action: "view" },
  "fiscal-xml-emitidos": { module: "fiscal", action: "view" },
  "fiscal-xml-recebidos": { module: "fiscal", action: "view" },
  "fiscal-certificado": { module: "fiscal", action: "view" },
  
  // CRM
  "crm-carteira": { module: "crm", action: "view" },
  "crm-historico": { module: "crm", action: "view" },
  "crm-campanhas": { module: "crm", action: "view" },
  "crm-lembretes": { module: "crm", action: "view" },
  "crm-aniversariantes": { module: "crm", action: "view" },
  "crm-fidelidade": { module: "crm", action: "view" },
  "crm-indicacoes": { module: "crm", action: "view" },
  "crm-pos-venda": { module: "crm", action: "view" },
  "crm-pesquisa": { module: "crm", action: "view" },
  
  // Relatórios
  "relatorios-comerciais": { module: "crm", action: "view" },
  "relatorios-estoque": { module: "stock", action: "view" },
  "relatorios-opticos": { module: "crm", action: "view" },
  "relatorios-financeiros": { module: "finance", action: "view" },
  "relatorios-fiscais": { module: "fiscal", action: "view" },
  
  // E-commerce
  "ecommerce-catalogo": { module: "crm", action: "view" },
  "ecommerce-produtos-publicados": { module: "stock", action: "view" },
  "ecommerce-pedidos-online": { module: "sales", action: "view" },
  "ecommerce-estoque-site": { module: "stock", action: "view" },
  "ecommerce-sincronizacao": { module: "settings", action: "view" },
  "ecommerce-cupons": { module: "sales", action: "view" },
  "ecommerce-clientes-online": { module: "crm", action: "view" },
  
  // Administração
  "admin-perfis": { module: "users", action: "view" },
  "admin-permissoes": { module: "users", action: "view" },
  "admin-migracoes": { module: "users", action: "view" },
  "admin-auditoria": { module: "users", action: "view" },
  "admin-politicas-seguranca": { module: "users", action: "view" },
  "admin-sessoes": { module: "users", action: "view" },
  "admin-logs": { module: "users", action: "view" },
  "admin-configuracoes": { module: "settings", action: "view" },
  "admin-integracoes": { module: "settings", action: "view" },
  "admin-webhooks": { module: "settings", action: "view" },
  "admin-api-keys": { module: "settings", action: "view" },
  "admin-backup": { module: "settings", action: "view" },
  "admin-monitoramento": { module: "settings", action: "view" },
  "admin-usuarios-perfis": { module: "users", action: "view" },
  
  // Configurações
  "settings-overview": { module: "settings", action: "view" },
  "settings-company": { module: "settings", action: "view" },
  "settings-branches": { module: "settings", action: "view" },
  "settings-fiscal": { module: "fiscal", action: "view" },
  "settings-pdv": { module: "settings", action: "view" },
  "settings-cash": { module: "finance", action: "view" },
  "settings-printing": { module: "settings", action: "view" },
  "settings-stock": { module: "stock", action: "view" },
  "settings-sales": { module: "sales", action: "view" },
  "settings-finance": { module: "finance", action: "view" },
  "settings-users-permissions": { module: "users", action: "view" },
  "settings-integrations": { module: "settings", action: "view" },
  "settings-audit": { module: "users", action: "view" },
  
  // Ajuda
  "ajuda-base-conhecimento": { module: "settings", action: "view" },
  "ajuda-tutoriais": { module: "settings", action: "view" },
  "ajuda-suporte": { module: "settings", action: "view" },
  "ajuda-sobre": { module: "settings", action: "view" },
  "ajuda-versao": { module: "settings", action: "view" },
  
  // PDV
  "pdv-nfce": { module: "fiscal", action: "view" },
  "pdv-balcao": { module: "sales", action: "view" },
  "pdv-caixa": { module: "finance", action: "view" },
  "pdv-orcamentos": { module: "sales", action: "view" },
  "pdv-pedidos": { module: "sales", action: "view" },
  "pdv-historico": { module: "sales", action: "view" },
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
    href: "/pdv/caixa"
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
  const { can } = usePermissions();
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

  // LEGACY_RBAC - Desativado em 26/05/2026: sempre mostra todos os itens sem verificação de permissão
  // Função auxiliar para verificar permissão de um item
  // Backend usa formato module.action (resource é null), não module.resource.action
  const hasPermissionForItem = (itemId: string): boolean => {
    // LEGACY_RBAC - Sempre retorna true (sem verificação de permissão)
    return true;
  };

  // LEGACY_RBAC - Desativado em 26/05/2026: não filtra itens por permissão
  // Função recursiva para filtrar itens e seus filhos
  const filterItem = (item: SidebarItemWithGroup): SidebarItemWithGroup | null => {
    // LEGACY_RBAC - Sempre retorna o item (sem filtro)
    return item;
  };

  const itemsToRender: SidebarItemWithGroup[] = baseItems; // LEGACY_RBAC - Sem filtro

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
            <span className="text-base font-bold">Ó</span>
          </div>
          {!isSidebarCollapsed && (
            <div className="flex flex-col min-w-0">
              <span className="text-[15px] font-semibold tracking-tight text-sidebar-foreground">Ótica SaaS</span>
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
        {(() => {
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
        })()}
      </div>

      {/* Footer premium */}
      <footer className="mt-auto shrink-0 border-t border-sidebar-border p-4 space-y-3">
        {!isSidebarCollapsed && (
          <>
            <div className="flex items-center gap-2 rounded-xl border border-white/[0.08] bg-white/[0.04] px-3 py-2.5 transition-colors hover:bg-white/[0.06]">
              <Users className="h-4 w-4 shrink-0 text-orange-400" />
              <select className="flex-1 min-w-0 bg-transparent text-[13px] font-medium outline-none text-zinc-200 cursor-pointer">
                <option>Equipe de vendas</option>
                <option>Matriz</option>
                <option>Filial Centro</option>
                <option>Filial Sul</option>
              </select>
            </div>
            <Link
              href="/upgrade-plano"
              className="flex w-full items-center justify-center gap-2 rounded-xl bg-primary px-4 py-2.5 text-[13px] font-semibold text-primary-foreground shadow-md transition-all duration-200 hover:opacity-90 hover:shadow-lg"
            >
              <Sparkles className="h-4 w-4" />
              Upgrade plano
            </Link>
            <p className="text-[10px] text-zinc-500 text-center">© {new Date().getFullYear()}</p>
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
                  <span className="text-base font-bold">Ó</span>
                </div>
                <div className="flex flex-col">
                  <span className="text-base font-semibold text-sidebar-foreground">Ótica SaaS</span>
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

