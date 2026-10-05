"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import {
  Search,
  DollarSign,
  Calendar,
  User,
  ShoppingBag,
  TrendingUp,
  TrendingDown,
  Info,
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  Filter,
  Eye,
  Activity,
  CreditCard,
  Layers,
  Printer,
  AlertCircle
} from "lucide-react";

import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { PageTitle } from "@/components/layout/PageTitle";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";

// Define DTO interfaces matching SalesMaintenanceService
interface SaleListItem {
  id: string;
  saleNumber: string | null;
  status: string;
  fiscalStatus: string;
  totalAmount: number;
  soldAt: string;
  customerName: string;
  sellerName: string;
}

interface SaleItemDetail {
  productId: string | null;
  description: string | null;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

interface TransmissionLog {
  attemptNumber: number;
  statusBefore: string;
  statusAfter: string;
  errorMessage: string | null;
  createdAt: string;
}

interface SaleStockMovement {
  id: string;
  productId: string;
  qty: number;
  type: string;
  createdAt: string;
}

interface SaleCashMovement {
  id: string;
  amount: number;
  type: string;
  description: string | null;
  createdAt: string;
}

interface SaleReceivable {
  id: string;
  installmentNumber: number;
  originalAmount: number;
  remainingAmount: number;
  status: string;
  dueDate: string;
}

interface SaleStatusHistory {
  status: string;
  changedAt: string;
  changedByUserId: string | null;
  notes: string | null;
}

interface SaleDetail {
  id: string;
  saleNumber: string | null;
  status: string;
  fiscalStatus: string;
  subtotalAmount: number;
  discountAmount: number;
  totalAmount: number;
  notes: string | null;
  soldAt: string;
  customerName: string;
  accessKey: string | null;
  protocol: string | null;
  sefazStatusCode: string | null;
  sefazMessage: string | null;
  xmlContent: string | null;
  items: SaleItemDetail[];
  transmissionLogs: TransmissionLog[];
  stockMovements: SaleStockMovement[];
  cashMovements: SaleCashMovement[];
  receivables: SaleReceivable[];
  statusHistory: SaleStatusHistory[];
}

const parsePaymentInfo = (notes: string | null) => {
  if (!notes) return null;
  const parts = notes.split('|');
  const paymentPart = parts.find(p => p.toLowerCase().includes("pagamento:"));
  if (!paymentPart) {
     const obsPayment = parts.find(p => p.toLowerCase().includes("obs/pagamento:"));
     if (obsPayment) {
        return {
           method: obsPayment.replace(/obs\/pagamento:\s*/i, "").trim(),
           received: null,
           change: null
        };
     }
     return null;
  }
  
  const methodMatch = paymentPart.match(/pagamento:\s*([^(|-]+)/i);
  let method = methodMatch ? methodMatch[1].trim() : "Não identificado";
  
  const fullMethodMatch = paymentPart.match(/pagamento:\s*([^|-]+)/i);
  if (fullMethodMatch) {
    method = fullMethodMatch[1].trim();
  }
  
  if (method.includes("(Recebido:")) {
    method = method.split("(Recebido:")[0].trim();
  }
  
  // Translate payment methods from code/English to Portuguese
  const methodMap: Record<string, string> = {
    pix: "PIX",
    cash: "Dinheiro",
    card: "Cartão",
    credit_card: "Cartão de Crédito",
    debit_card: "Cartão de Débito",
    bank_transfer: "Transferência Bancária",
    boleto: "Boleto Bancário",
    check: "Cheque"
  };

  const lowerMethod = method.toLowerCase().trim();
  if (methodMap[lowerMethod]) {
    method = methodMap[lowerMethod];
  } else {
    // Format Card Installments (e.g., Cartão (7) -> Cartão em 7x)
    method = method.replace(/(Cartão|CARTÃO|cartão)\s*\((\d+)\)/gi, "Cartão em $2x");
    // Strip redundant currency details like (R$ 1625,00) since it's displayed separately
    method = method.replace(/\s*\(\s*R\$\s*[\d,.]+\s*\)/gi, "").trim();
  }
  
  const receivedMatch = paymentPart.match(/recebido:\s*R\$\s*([\d,.]+)/i);
  const changeMatch = paymentPart.match(/troco:\s*R\$\s*([\d,.]+)/i);
  
  return {
    method: method,
    received: receivedMatch ? receivedMatch[1].trim() : null,
    change: changeMatch ? changeMatch[1].trim() : null
  };
};

const parseLegacyDoc = (notes: string | null) => {
  if (!notes) return null;
  const match = notes.match(/DocLegado:\s*([^\s|]+)/i);
  return match ? match[1] : null;
};

const formatObservations = (notes: string | null) => {
  if (!notes) return "Sem observações adicionais";
  let clean = notes;
  // Remove DocLegado pattern
  clean = clean.replace(/DocLegado:\s*[^\s|]+\s*\|?/gi, "");
  // Remove "Migração Legada" patterns
  clean = clean.replace(/Migração Legada\s*-\s*Obs:\s*/gi, "");
  clean = clean.replace(/Migração Legada\s*/gi, "");
  // Remove "Obs: " prefix if present
  clean = clean.replace(/^\s*Obs:\s*/gi, "");
  clean = clean.replace(/\|\s*Obs:\s*/gi, " ");
  // Remove the payment details part
  clean = clean.replace(/\|\s*Pagamento:[\s\S]*/gi, "");
  clean = clean.replace(/Pagamento:[\s\S]*/gi, "");
  clean = clean.trim();
  // Strip starting/ending dashes/pipes
  clean = clean.replace(/^[|-]\s*/, "").replace(/\s*[|-]$/, "").trim();
  
  return clean || "Sem observações adicionais";
};

export default function SalesMaintenancePage() {
  const [loading, setLoading] = useState(true);
  const [sales, setSales] = useState<SaleListItem[]>([]);
  
  // Filter States
  const [searchQuery, setSearchQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [periodPreset, setPeriodPreset] = useState("all"); // all, today, 7days, 30days, 90days
  
  // Pagination & Sorting States
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [sortBy, setSortBy] = useState<"date" | "number" | "amount">("date");
  const [sortOrder, setSortOrder] = useState<"desc" | "asc">("desc");

  // Selected Sale Details Modal
  const [selectedSaleId, setSelectedSaleId] = useState<string | null>(null);
  const [saleDetail, setSaleDetail] = useState<SaleDetail | null>(null);
  const [loadingDetail, setLoadingDetail] = useState(false);

  // Fetch sales list
  useEffect(() => {
    async function fetchSales() {
      setLoading(true);
      try {
        const response = await fetch("/api/sales/maintenance");
        if (response.ok) {
          const data = await response.json();
          const list = Array.isArray(data) ? data : (Array.isArray(data?.items) ? data.items : []);
          setSales(list);
        } else {
          toast.error("Erro ao carregar lista de vendas.");
        }
      } catch (err) {
        console.error(err);
        toast.error("Erro de conexão ao buscar vendas.");
      } finally {
        setLoading(false);
      }
    }
    fetchSales();
  }, []);

  // Fetch single sale details
  useEffect(() => {
    if (!selectedSaleId) {
      setSaleDetail(null);
      return;
    }

    async function fetchDetails() {
      setLoadingDetail(true);
      try {
        const response = await fetch(`/api/sales/${selectedSaleId}/maintenance-details`);
        if (response.ok) {
          const data = await response.json();
          setSaleDetail(data);
        } else {
          toast.error("Erro ao carregar detalhes da venda.");
        }
      } catch (err) {
        console.error(err);
        toast.error("Erro de conexão ao carregar detalhes.");
      } finally {
        setLoadingDetail(false);
      }
    }
    fetchDetails();
  }, [selectedSaleId]);

  // Format currency
  const formatBRL = (val: number) => {
    return new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(val);
  };

  // Format Date Helper
  const formatDate = (dateStr: string) => {
    const d = new Date(dateStr);
    return d.toLocaleDateString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
  };

  // Format Date Only Helper
  const formatDateOnly = (dateStr: string) => {
    const d = new Date(dateStr);
    return d.toLocaleDateString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric", timeZone: "UTC" });
  };

  const handlePrintCupom = () => {
    if (!saleDetail) return;
    const printWindow = window.open("", "_blank");
    if (!printWindow) {
      toast.error("Por favor, permita popups para imprimir o cupom.");
      return;
    }

    const itemsHtml = (saleDetail.items || []).map(item => `
      <tr>
        <td style="font-size: 11px; padding: 4px 0;">${item.description || 'Produto'}</td>
        <td style="font-size: 11px; padding: 4px 0; text-align: center;">${item.quantity}</td>
        <td style="font-size: 11px; padding: 4px 0; text-align: right;">${formatBRL(item.unitPrice)}</td>
        <td style="font-size: 11px; padding: 4px 0; text-align: right;">${formatBRL(item.lineTotal)}</td>
      </tr>
    `).join('');

    const receivablesHtml = (saleDetail.receivables || []).map(rec => `
      <div style="display: flex; justify-content: space-between; font-size: 11px; margin-top: 2px;">
        <span>Parc. ${rec.installmentNumber} (Venc: ${formatDateOnly(rec.dueDate)})</span>
        <span>${formatBRL(rec.remainingAmount)} [${rec.status === 'paid' ? 'PAGO' : 'ABERTO'}]</span>
      </div>
    `).join('');

    printWindow.document.write(`
      <html>
        <head>
          <title>Cupom de Venda #${saleDetail.saleNumber || saleDetail.id}</title>
          <style>
            @media print {
              @page { margin: 0; }
              body { margin: 0; padding: 10px; font-family: monospace; color: #000; width: 80mm; }
            }
            body { font-family: monospace; padding: 15px; max-width: 80mm; margin: 0 auto; }
            .separator { border-top: 1px dashed #000; margin: 8px 0; }
            .text-center { text-align: center; }
            .font-bold { font-weight: bold; }
          </style>
        </head>
        <body>
          <div class="text-center font-bold" style="font-size: 14px;">ÓTICA SAAS</div>
          <div class="text-center" style="font-size: 10px; margin-top: 2px;">Retaguarda & Gestão Óptica</div>
          <div class="separator"></div>
          <div style="font-size: 11px;">
            <div><b>Venda:</b> #${saleDetail.saleNumber || 'Sem número'}</div>
            <div><b>Data:</b> ${formatDate(saleDetail.soldAt)}</div>
            <div><b>Cliente:</b> ${saleDetail.customerName || 'Consumidor Final'}</div>
          </div>
          <div class="separator"></div>
          <table style="width: 100%; border-collapse: collapse;">
            <thead>
              <tr style="border-bottom: 1px dashed #000;">
                <th style="font-size: 11px; text-align: left; padding-bottom: 4px;">Item</th>
                <th style="font-size: 11px; text-align: center; padding-bottom: 4px;">Qtd</th>
                <th style="font-size: 11px; text-align: right; padding-bottom: 4px;">V.Unit</th>
                <th style="font-size: 11px; text-align: right; padding-bottom: 4px;">Subtotal</th>
              </tr>
            </thead>
            <tbody>
              ${itemsHtml || '<tr><td colspan="4" style="text-align:center;font-size:11px;padding:8px 0;">Nenhum item</td></tr>'}
            </tbody>
          </table>
          <div class="separator"></div>
          <div style="font-size: 11px;">
            <div style="display: flex; justify-content: space-between;">
              <span>Subtotal:</span>
              <span>${formatBRL(saleDetail.subtotalAmount)}</span>
            </div>
            <div style="display: flex; justify-content: space-between;">
              <span>Desconto:</span>
              <span>${formatBRL(saleDetail.discountAmount)}</span>
            </div>
            <div style="display: flex; justify-content: space-between; font-weight: bold; font-size: 12px; margin-top: 4px;">
              <span>TOTAL LÍQUIDO:</span>
              <span>${formatBRL(saleDetail.totalAmount)}</span>
            </div>
          </div>
          ${receivablesHtml ? `
            <div class="separator"></div>
            <div style="font-size: 11px; font-weight: bold; margin-bottom: 4px;">FINANCEIRO / PARCELAS:</div>
            ${receivablesHtml}
          ` : ''}
          <div class="separator"></div>
          <div class="text-center" style="font-size: 10px; margin-top: 10px;">Obrigado pela preferência!</div>
          <script>
            window.onload = function() {
              window.print();
              setTimeout(function() { window.close(); }, 500);
            }
          </script>
        </body>
      </html>
    `);
    printWindow.document.close();
  };

  // Filter Sales
  const filteredSales = useMemo(() => {
    return sales.filter((sale) => {
      // 1. Search Query (Number, Client Name, Seller Name)
      const matchesSearch = 
        searchQuery === "" ||
        (sale.saleNumber && sale.saleNumber.toLowerCase().includes(searchQuery.toLowerCase())) ||
        (sale.customerName && sale.customerName.toLowerCase().includes(searchQuery.toLowerCase())) ||
        (sale.sellerName && sale.sellerName.toLowerCase().includes(searchQuery.toLowerCase()));

      // 2. Status Filter
      const matchesStatus = 
        statusFilter === "all" || 
        sale.status.toLowerCase() === statusFilter.toLowerCase();

      // 3. Period Filter
      let matchesPeriod = true;
      if (periodPreset !== "all") {
        const saleDate = new Date(sale.soldAt).getTime();
        const now = new Date().getTime();
        if (periodPreset === "today") {
          const todayStart = new Date().setHours(0, 0, 0, 0);
          matchesPeriod = saleDate >= todayStart;
        } else if (periodPreset === "7days") {
          matchesPeriod = now - saleDate <= 7 * 24 * 60 * 60 * 1000;
        } else if (periodPreset === "30days") {
          matchesPeriod = now - saleDate <= 30 * 24 * 60 * 60 * 1000;
        } else if (periodPreset === "90days") {
          matchesPeriod = now - saleDate <= 90 * 24 * 60 * 60 * 1000;
        }
      }

      return matchesSearch && matchesStatus && matchesPeriod;
    });
  }, [sales, searchQuery, statusFilter, periodPreset]);

  // Sort Sales
  const sortedSales = useMemo(() => {
    const sorted = [...filteredSales];
    sorted.sort((a, b) => {
      let comparison = 0;
      if (sortBy === "date") {
        comparison = new Date(a.soldAt).getTime() - new Date(b.soldAt).getTime();
      } else if (sortBy === "number") {
        comparison = (a.saleNumber || "").localeCompare(b.saleNumber || "");
      } else if (sortBy === "amount") {
        comparison = a.totalAmount - b.totalAmount;
      }
      return sortOrder === "asc" ? comparison : -comparison;
    });
    return sorted;
  }, [filteredSales, sortBy, sortOrder]);

  // Paginated Sales
  const paginatedSales = useMemo(() => {
    const startIndex = (currentPage - 1) * pageSize;
    return sortedSales.slice(startIndex, startIndex + pageSize);
  }, [sortedSales, currentPage, pageSize]);

  // Total pages
  const totalPages = Math.ceil(sortedSales.length / pageSize) || 1;

  // Reset page on search or filter change
  useEffect(() => {
    setCurrentPage(1);
  }, [searchQuery, statusFilter, periodPreset, sortBy, sortOrder]);

  // Calculate dynamic KPIs from the current filtered list
  const kpis = useMemo(() => {
    const totalCount = filteredSales.length;
    const completedSales = filteredSales.filter(s => s.status.toLowerCase() === "completed");
    const cancelledSales = filteredSales.filter(s => s.status.toLowerCase() === "cancelled" || s.status.toLowerCase() === "canceled");
    const totalRevenue = completedSales.reduce((acc, curr) => acc + curr.totalAmount, 0);
    const averageTicket = totalCount > 0 ? totalRevenue / completedSales.length : 0;

    // Calculate monthly comparison based on all sales
    const now = sales.length > 0 
      ? new Date(Math.max(...sales.map(s => new Date(s.soldAt).getTime())))
      : new Date();
      
    const thisMonthYear = now.getFullYear();
    const thisMonthVal = now.getMonth();
    const lastMonthYear = thisMonthVal === 0 ? thisMonthYear - 1 : thisMonthYear;
    const lastMonthVal = thisMonthVal === 0 ? 11 : thisMonthVal - 1;

    const thisMonthSales = sales.filter(s => {
      const d = new Date(s.soldAt);
      return d.getFullYear() === thisMonthYear && d.getMonth() === thisMonthVal && s.status.toLowerCase() === "completed";
    });

    const lastMonthSales = sales.filter(s => {
      const d = new Date(s.soldAt);
      return d.getFullYear() === lastMonthYear && d.getMonth() === lastMonthVal && s.status.toLowerCase() === "completed";
    });

    let monthlyDiffPct = 0;
    if (lastMonthSales.length > 0) {
      monthlyDiffPct = ((thisMonthSales.length - lastMonthSales.length) / lastMonthSales.length) * 100;
    } else if (thisMonthSales.length > 0) {
      monthlyDiffPct = 100;
    }

    // Historical best month
    const monthlyCounts: Record<string, number> = {};
    sales.forEach(s => {
      if (s.status.toLowerCase() === "completed") {
        const d = new Date(s.soldAt);
        const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`;
        monthlyCounts[key] = (monthlyCounts[key] || 0) + 1;
      }
    });

    let bestMonthKey = "";
    let maxCount = 0;
    Object.entries(monthlyCounts).forEach(([key, count]) => {
      if (count > maxCount) {
        maxCount = count;
        bestMonthKey = key;
      }
    });

    let bestMonthText = "Sem dados";
    if (bestMonthKey) {
      const [year, month] = bestMonthKey.split("-");
      const monthNames = ["Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez"];
      bestMonthText = `${monthNames[parseInt(month) - 1]}/${year}`;
    }

    return {
      totalCount,
      totalRevenue,
      averageTicket,
      cancelledCount: cancelledSales.length,
      monthlyDiffPct,
      bestMonthText
    };
  }, [sales, filteredSales]);

  // Trigger sorting
  const handleSort = (field: "date" | "number" | "amount") => {
    if (sortBy === field) {
      setSortOrder(sortOrder === "asc" ? "desc" : "asc");
    } else {
      setSortBy(field);
      setSortOrder("desc");
    }
  };

  return (
    <div className="space-y-6 pb-12 text-slate-800">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Comercial" },
          { label: "Manutenção de Vendas" }
        ]}
      />

      <PageTitle
        title="Manutenção de Vendas"
        description="Consulte, filtre e analise o histórico completo das vendas da ótica."
      />

      {/* KPI Cards Section */}
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        {/* KPI 1 */}
        <Card className="relative overflow-hidden bg-white border border-slate-200 shadow-sm transition-transform duration-300 hover:scale-[1.02]">
          <CardContent className="p-6">
            <div className="flex justify-between items-center">
              <div>
                <p className="text-xs font-semibold uppercase tracking-wider text-slate-500">Crescimento Mensal</p>
                <h3 className={`text-2xl font-bold mt-1 ${kpis.monthlyDiffPct >= 0 ? "text-emerald-600" : "text-rose-600"}`}>
                  {kpis.monthlyDiffPct >= 0 ? "+" : ""}{kpis.monthlyDiffPct.toFixed(1)}%
                </h3>
              </div>
              <div className={`p-3 rounded-xl ${kpis.monthlyDiffPct >= 0 ? "bg-emerald-50 text-emerald-600" : "bg-rose-50 text-rose-600"}`}>
                {kpis.monthlyDiffPct >= 0 ? <TrendingUp className="w-6 h-6" /> : <TrendingDown className="w-6 h-6" />}
              </div>
            </div>
            <div className="mt-4 flex items-center text-xs text-slate-500 gap-1">
              <Info className="w-3.5 h-3.5 text-slate-400" />
              <span>Melhor mês: {kpis.bestMonthText}</span>
            </div>
          </CardContent>
        </Card>

        {/* KPI 2 */}
        <Card className="relative overflow-hidden bg-white border border-slate-200 shadow-sm transition-transform duration-300 hover:scale-[1.02]">
          <CardContent className="p-6">
            <div className="flex justify-between items-center">
              <div>
                <p className="text-xs font-semibold uppercase tracking-wider text-slate-500">Ticket Médio</p>
                <h3 className="text-2xl font-bold mt-1 text-sky-600">{formatBRL(kpis.averageTicket)}</h3>
              </div>
              <div className="p-3 bg-sky-50 text-sky-600 rounded-xl">
                <DollarSign className="w-6 h-6" />
              </div>
            </div>
            <div className="mt-4 flex items-center text-xs text-slate-500 gap-1">
              <Activity className="w-3.5 h-3.5 text-slate-400" />
              <span>Média por venda concluída</span>
            </div>
          </CardContent>
        </Card>

        {/* KPI 3 */}
        <Card className="relative overflow-hidden bg-white border border-slate-200 shadow-sm transition-transform duration-300 hover:scale-[1.02]">
          <CardContent className="p-6">
            <div className="flex justify-between items-center">
              <div>
                <p className="text-xs font-semibold uppercase tracking-wider text-slate-500">Quantidade Vendas</p>
                <h3 className="text-2xl font-bold mt-1 text-slate-800">{kpis.totalCount}</h3>
              </div>
              <div className="p-3 bg-slate-100 text-slate-600 rounded-xl">
                <ShoppingBag className="w-6 h-6" />
              </div>
            </div>
            <div className="mt-4 flex items-center text-xs text-slate-500 gap-1">
              <Filter className="w-3.5 h-3.5 text-slate-400" />
              <span>Vendas no período filtrado</span>
            </div>
          </CardContent>
        </Card>

        {/* KPI 4 */}
        <Card className="relative overflow-hidden bg-white border border-slate-200 shadow-sm transition-transform duration-300 hover:scale-[1.02]">
          <CardContent className="p-6">
            <div className="flex justify-between items-center">
              <div>
                <p className="text-xs font-semibold uppercase tracking-wider text-slate-500">Canceladas</p>
                <h3 className="text-2xl font-bold mt-1 text-rose-600">{kpis.cancelledCount}</h3>
              </div>
              <div className="p-3 bg-rose-50 text-rose-600 rounded-xl">
                <TrendingDown className="w-6 h-6" />
              </div>
            </div>
            <div className="mt-4 flex items-center text-xs text-slate-500 gap-1">
              <AlertCircle className="w-3.5 h-3.5 text-rose-600/70" />
              <span>Estornos realizados no período</span>
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Filter and Table Section (LIGHT STYLE) */}
      <section className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between mb-6">
          {/* Search Box */}
          <div className="relative flex-1 max-w-md">
            <Search className="absolute left-3 top-2.5 h-4.5 w-4.5 text-slate-400" />
            <input
              placeholder="Buscar por Nº da venda, cliente ou vendedor..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className="w-full h-10 pl-10 pr-4 bg-slate-50/50 border border-slate-200 rounded-xl text-sm text-slate-900 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-orange-500/20 focus:border-orange-500 transition-all duration-300"
            />
          </div>

          {/* Preset Filters */}
          <div className="flex flex-wrap items-center gap-3">
            {/* Status Select */}
            <div className="flex items-center gap-2">
              <span className="text-xs text-slate-500 font-medium">Status:</span>
              <select
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="h-9 px-3 bg-white border border-slate-200 rounded-xl text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-orange-500/20 focus:border-orange-500"
              >
                <option value="all">Todos os Status</option>
                <option value="completed">Concluída</option>
                <option value="cancelled">Cancelada</option>
                <option value="draft">Rascunho</option>
              </select>
            </div>

            {/* Date Preset Select */}
            <div className="flex items-center gap-2">
              <span className="text-xs text-slate-500 font-medium">Período:</span>
              <select
                value={periodPreset}
                onChange={(e) => setPeriodPreset(e.target.value)}
                className="h-9 px-3 bg-white border border-slate-200 rounded-xl text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-orange-500/20 focus:border-orange-500"
              >
                <option value="all">Histórico Completo</option>
                <option value="today">Hoje</option>
                <option value="7days">Últimos 7 dias</option>
                <option value="30days">Últimos 30 dias</option>
                <option value="90days">Últimos 90 dias</option>
              </select>
            </div>

            {/* Page Size Select */}
            <div className="flex items-center gap-2">
              <span className="text-xs text-slate-500 font-medium">Exibir:</span>
              <select
                value={pageSize}
                onChange={(e) => setPageSize(Number(e.target.value))}
                className="h-9 px-3 bg-white border border-slate-200 rounded-xl text-xs text-slate-700 focus:outline-none focus:ring-2 focus:ring-orange-500/20 focus:border-orange-500"
              >
                <option value={20}>20 por página</option>
                <option value={50}>50 por página</option>
                <option value={100}>100 por página</option>
              </select>
            </div>
          </div>
        </div>

        {/* Datatable - Clean Light Design with Alternating Orange Lines */}
        <div className="overflow-x-auto rounded-xl border border-slate-200">
          <table className="w-full text-left text-sm text-slate-700">
            <thead className="bg-slate-50 text-xs font-semibold uppercase tracking-wider text-slate-500 border-b border-slate-200">
              <tr>
                <th className="py-3.5 px-4 cursor-pointer hover:text-slate-800 transition-colors" onClick={() => handleSort("number")}>
                  <div className="flex items-center gap-1.5">
                    Nº da Venda
                    {sortBy === "number" && (sortOrder === "asc" ? " ↑" : " ↓")}
                  </div>
                </th>
                <th className="py-3.5 px-4 cursor-pointer hover:text-slate-800 transition-colors" onClick={() => handleSort("date")}>
                  <div className="flex items-center gap-1.5">
                    Data e Horário
                    {sortBy === "date" && (sortOrder === "asc" ? " ↑" : " ↓")}
                  </div>
                </th>
                <th className="py-3.5 px-4">Cliente</th>
                <th className="py-3.5 px-4">Vendedor</th>
                <th className="py-3.5 px-4 cursor-pointer hover:text-slate-800 transition-colors" onClick={() => handleSort("amount")}>
                  <div className="flex items-center gap-1.5">
                    Valor Total
                    {sortBy === "amount" && (sortOrder === "asc" ? " ↑" : " ↓")}
                  </div>
                </th>
                <th className="py-3.5 px-4 text-center">Status</th>
                <th className="py-3.5 px-4 text-right">Ações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {loading ? (
                <tr>
                  <td colSpan={7} className="py-12 text-center text-slate-400">
                    <div className="flex flex-col items-center justify-center gap-3">
                      <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-orange-500"></div>
                      <span>Processando e carregando dados das vendas...</span>
                    </div>
                  </td>
                </tr>
              ) : paginatedSales.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-12 text-center text-slate-400">
                    Nenhuma venda encontrada com os filtros aplicados.
                  </td>
                </tr>
              ) : (
                paginatedSales.map((sale, index) => (
                  <tr 
                    key={sale.id} 
                    className={`transition-colors duration-150 ${
                      index % 2 === 1 ? "bg-amber-500/[0.03]" : "bg-white"
                    } hover:bg-orange-50/50`}
                  >
                    <td className="py-3.5 px-4 font-mono font-medium text-slate-800">
                      {sale.saleNumber || "SEM NÚMERO"}
                    </td>
                    <td className="py-3.5 px-4 text-slate-500">
                      {formatDate(sale.soldAt)}
                    </td>
                    <td className="py-3.5 px-4 font-medium text-slate-900">
                      {sale.customerName}
                    </td>
                    <td className="py-3.5 px-4 text-slate-600 font-medium">
                      {sale.sellerName || "Vendedor Geral"}
                    </td>
                    <td className="py-3.5 px-4 text-slate-900 font-bold">
                      {formatBRL(sale.totalAmount)}
                    </td>
                    <td className="py-3.5 px-4 text-center">
                      <Badge className={
                        sale.status.toLowerCase() === "completed" 
                          ? "bg-emerald-50 text-emerald-700 border border-emerald-200"
                          : sale.status.toLowerCase() === "cancelled" || sale.status.toLowerCase() === "canceled"
                          ? "bg-rose-50 text-rose-700 border border-rose-200"
                          : "bg-slate-50 text-slate-700 border border-slate-200"
                      }>
                        {sale.status.toLowerCase() === "completed" ? "Concluída" : sale.status.toLowerCase() === "cancelled" || sale.status.toLowerCase() === "canceled" ? "Cancelada" : "Rascunho"}
                      </Badge>
                    </td>
                    <td className="py-3.5 px-4 text-right">
                      <Button
                        size="sm"
                        variant="ghost"
                        onClick={() => setSelectedSaleId(sale.id)}
                        className="h-8 w-8 p-0 text-slate-500 hover:text-orange-600 hover:bg-orange-50 rounded-lg transition-colors"
                      >
                        <Eye className="w-4 h-4" />
                      </Button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination Section */}
        {!loading && sortedSales.length > 0 && (
          <div className="flex flex-col sm:flex-row items-center justify-between gap-4 mt-6 text-sm text-slate-500">
            <div>
              Mostrando <span className="font-semibold text-slate-800">{Math.min(sortedSales.length, (currentPage - 1) * pageSize + 1)}</span> a <span className="font-semibold text-slate-800">{Math.min(sortedSales.length, currentPage * pageSize)}</span> de <span className="font-semibold text-slate-800">{sortedSales.length}</span> vendas
            </div>

            <div className="flex items-center gap-1.5">
              {/* First Page */}
              <Button
                variant="outline"
                size="sm"
                className="h-8 w-8 p-0 bg-white border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-30 rounded-lg"
                onClick={() => setCurrentPage(1)}
                disabled={currentPage === 1}
              >
                <ChevronsLeft className="w-4 h-4" />
              </Button>

              {/* Prev Page */}
              <Button
                variant="outline"
                size="sm"
                className="h-8 w-8 p-0 bg-white border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-30 rounded-lg"
                onClick={() => setCurrentPage(prev => Math.max(1, prev - 1))}
                disabled={currentPage === 1}
              >
                <ChevronLeft className="w-4 h-4" />
              </Button>

              {/* Page Numbers Indicator */}
              <span className="px-3 py-1 bg-white border border-slate-200 rounded-lg text-xs font-semibold text-slate-700">
                Pág. {currentPage} de {totalPages}
              </span>

              {/* Next Page */}
              <Button
                variant="outline"
                size="sm"
                className="h-8 w-8 p-0 bg-white border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-30 rounded-lg"
                onClick={() => setCurrentPage(prev => Math.min(totalPages, prev + 1))}
                disabled={currentPage === totalPages}
              >
                <ChevronRight className="w-4 h-4" />
              </Button>

              {/* Last Page */}
              <Button
                variant="outline"
                size="sm"
                className="h-8 w-8 p-0 bg-white border-slate-200 text-slate-600 hover:bg-slate-50 disabled:opacity-30 rounded-lg"
                onClick={() => setCurrentPage(totalPages)}
                disabled={currentPage === totalPages}
              >
                <ChevronsRight className="w-4 h-4" />
              </Button>
            </div>
          </div>
        )}
      </section>

      <Dialog open={!!selectedSaleId} onOpenChange={(open) => !open && setSelectedSaleId(null)}>
        <DialogContent className="sm:max-w-[1200px] w-[95vw] sm:aspect-[16/9] sm:h-[85vh] bg-white border border-slate-200 text-slate-800 shadow-2xl p-8 rounded-2xl flex flex-col gap-6 overflow-hidden">
          <DialogHeader className="border-b border-slate-100 pb-4">
            <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
              <div>
                <DialogTitle className="text-2xl font-bold flex flex-wrap items-center gap-2 text-slate-900">
                  <span>Detalhamento da Venda</span>
                  {saleDetail?.saleNumber && (
                    <span className="px-3 py-1 bg-orange-50 text-orange-600 rounded-lg text-xs font-mono font-bold" title="Número da Venda no Sistema">
                      Venda: #{saleDetail.saleNumber}
                    </span>
                  )}
                  {parseLegacyDoc(saleDetail?.notes ?? null) && (
                    <span className="px-3 py-1 bg-sky-50 text-sky-600 rounded-lg text-xs font-mono font-bold" title="Número do Documento Legado">
                      Doc: #{parseLegacyDoc(saleDetail?.notes ?? null)}
                    </span>
                  )}
                </DialogTitle>

              </div>
              <div className="flex items-center gap-3">
                <Badge className={
                  saleDetail?.status.toLowerCase() === "completed" 
                    ? "bg-emerald-50 text-emerald-700 border border-emerald-200 text-xs px-3 py-1"
                    : saleDetail?.status.toLowerCase() === "cancelled" || saleDetail?.status.toLowerCase() === "canceled"
                    ? "bg-rose-50 text-rose-700 border border-rose-200 text-xs px-3 py-1"
                    : "bg-slate-50 text-slate-700 border border-slate-200 text-xs px-3 py-1"
                }>
                  {saleDetail?.status.toLowerCase() === "completed" ? "Concluída" : saleDetail?.status.toLowerCase() === "cancelled" || saleDetail?.status.toLowerCase() === "canceled" ? "Cancelada" : "Rascunho"}
                </Badge>
              </div>
            </div>
          </DialogHeader>

          {loadingDetail ? (
            <div className="py-32 text-center text-slate-500 flex flex-col items-center justify-center gap-3">
              <div className="animate-spin rounded-full h-10 w-10 border-b-2 border-orange-500"></div>
              <span className="text-sm font-medium">Carregando dados complementares, recebíveis e estoque...</span>
            </div>
          ) : !saleDetail ? (
            <div className="py-16 text-center text-slate-400">
              Falha ao carregar informações da venda.
            </div>
          ) : (
            <div className="flex-1 overflow-y-auto pr-1 grid gap-6 lg:grid-cols-3 items-start">
              {/* Left & Middle Column (2/3 width on large screens) */}
              <div className="lg:col-span-2 space-y-6">
                {/* Info Cards Grid */}
                <div className="grid gap-4 sm:grid-cols-3">
                  <div className="bg-slate-50 p-4 border border-slate-100 rounded-xl">
                    <span className="block text-[10px] text-slate-400 font-bold uppercase tracking-wider mb-1">Cliente</span>
                    <span className="font-bold text-slate-800 text-sm block">{saleDetail.customerName}</span>
                    <span className="text-[11px] text-slate-500 block mt-0.5">Consumidor cadastrado</span>
                  </div>
                  <div className="bg-slate-50 p-4 border border-slate-100 rounded-xl">
                    <span className="block text-[10px] text-slate-400 font-bold uppercase tracking-wider mb-1">Data e Horário</span>
                    <span className="font-bold text-slate-800 text-sm block">{formatDate(saleDetail.soldAt)}</span>
                    <span className="text-[11px] text-slate-500 block mt-0.5">Emissão da nota</span>
                  </div>
                  <div className="bg-slate-50 p-4 border border-slate-100 rounded-xl">
                    <span className="block text-[10px] text-slate-400 font-bold uppercase tracking-wider mb-1">Observações</span>
                    <span className="font-medium text-slate-600 text-xs block truncate" title={formatObservations(saleDetail.notes)}>
                      {formatObservations(saleDetail.notes)}
                    </span>
                  </div>
                </div>

                {/* Items Section */}
                <div>
                  <h4 className="text-sm font-bold text-slate-800 mb-3 flex items-center gap-1.5 border-b border-slate-100 pb-2">
                    <ShoppingBag className="w-4.5 h-4.5 text-orange-500" />
                    Itens da Venda ({saleDetail.items.length})
                  </h4>
                  <div className="border border-slate-150 rounded-xl overflow-hidden shadow-sm bg-white">
                    <table className="w-full text-left text-xs text-slate-700">
                      <thead className="bg-slate-50/80 text-slate-500 font-bold border-b border-slate-150">
                        <tr>
                          <th className="py-3 px-4">Código/SKU</th>
                          <th className="py-3 px-4">Produto</th>
                          <th className="py-3 px-4 text-center">Qtd</th>
                          <th className="py-3 px-4 text-right">Valor Unitário</th>
                          <th className="py-3 px-4 text-right">Subtotal</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {saleDetail.items.length === 0 ? (
                          <tr>
                            <td colSpan={5} className="py-8 text-center text-slate-400">
                              Nenhum item encontrado nesta venda.
                            </td>
                          </tr>
                        ) : (
                          saleDetail.items.map((item, idx) => (
                            <tr key={idx} className="hover:bg-slate-50/40 transition-colors">
                              <td className="py-3 px-4 font-mono text-slate-500">{item.productId ? item.productId.substring(0, 8) : "—"}</td>
                              <td className="py-3 px-4 text-slate-900 font-semibold">{item.description || "Produto sem descrição"}</td>
                              <td className="py-3 px-4 text-center font-bold text-slate-800">
                                <span className="inline-block px-2 py-0.5 bg-slate-100 rounded-md text-xs">
                                  {item.quantity}
                                </span>
                              </td>
                              <td className="py-3 px-4 text-right text-slate-500">{formatBRL(item.unitPrice)}</td>
                              <td className="py-3 px-4 text-right text-slate-900 font-bold">{formatBRL(item.lineTotal)}</td>
                            </tr>
                          ))
                        )}
                      </tbody>
                    </table>
                  </div>
                </div>

                {/* Status Timeline */}
                {saleDetail.statusHistory.length > 0 && (
                  <div>
                    <h4 className="text-sm font-bold text-slate-800 mb-3 flex items-center gap-1.5 border-b border-slate-100 pb-2">
                      <Activity className="w-4.5 h-4.5 text-purple-600" />
                      Histórico de Status da Venda
                    </h4>
                    <div className="bg-slate-50/50 border border-slate-100 rounded-xl p-4 space-y-4">
                      <div className="border-l-2 border-slate-200 ml-3 space-y-4 py-1">
                        {saleDetail.statusHistory.map((hist, idx) => (
                          <div key={idx} className="relative pl-6">
                            <div className="absolute -left-[7px] top-1.5 w-3 h-3 rounded-full border-2 border-white bg-orange-500 shadow-sm" />
                            <div className="text-xs text-slate-500 flex items-center gap-1.5">
                              <span className="font-bold text-slate-700 uppercase tracking-wide">
                                {hist.status.toUpperCase()}
                              </span>
                              <span>•</span>
                              <span>{formatDate(hist.changedAt)}</span>
                            </div>
                            {hist.notes && <p className="text-xs text-slate-400 mt-1 pl-1 bg-white border border-slate-100 p-2 rounded-lg max-w-md">{hist.notes}</p>}
                          </div>
                        ))}
                      </div>
                    </div>
                  </div>
                )}
              </div>

              {/* Right Column (1/3 width on large screens) */}
              <div className="space-y-6">
                {/* Payment Details Card */}
                {(() => {
                  const payInfo = parsePaymentInfo(saleDetail.notes);
                  if (!payInfo) return null;
                  return (
                    <Card className="border border-slate-200 shadow-sm overflow-hidden bg-white">
                      <div className="bg-slate-50 px-4 py-3 border-b border-slate-200">
                        <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-1.5">
                          <CreditCard className="w-4 h-4 text-emerald-600" />
                          Detalhes do Pagamento
                        </h4>
                      </div>
                      <CardContent className="p-4 space-y-3 text-xs">
                        <div className="flex justify-between font-semibold">
                          <span className="text-slate-500 font-semibold">Forma de Pagamento</span>
                          <span className="text-slate-800 font-bold uppercase">{payInfo.method}</span>
                        </div>
                        {payInfo.received && (
                          <div className="flex justify-between font-semibold">
                            <span className="text-slate-500">Valor Recebido</span>
                            <span className="text-slate-800 font-bold">R$ {payInfo.received}</span>
                          </div>
                        )}
                        {payInfo.change && (
                          <div className="flex justify-between font-semibold">
                            <span className="text-slate-500">Troco</span>
                            <span className="text-slate-800 font-bold text-emerald-600">R$ {payInfo.change}</span>
                          </div>
                        )}
                      </CardContent>
                    </Card>
                  );
                })()}

                {/* Financial Summary */}
                <Card className="border border-slate-200 shadow-sm overflow-hidden">
                  <div className="bg-slate-50 px-4 py-3 border-b border-slate-200">
                    <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-1.5">
                      <Layers className="w-4 h-4 text-orange-500" />
                      Resumo Financeiro
                    </h4>
                  </div>
                  <CardContent className="p-4 space-y-3">
                    <div className="flex justify-between text-xs text-slate-500 font-semibold">
                      <span>Subtotal da Venda</span>
                      <span className="text-slate-700 font-bold">{formatBRL(saleDetail.subtotalAmount)}</span>
                    </div>
                    <div className="flex justify-between text-xs text-slate-500 font-semibold">
                      <span>Desconto Concedido</span>
                      <span className="text-rose-600 font-bold">{formatBRL(saleDetail.discountAmount)}</span>
                    </div>
                    <hr className="border-slate-100" />
                    <div className="flex justify-between font-extrabold text-slate-900 items-baseline pt-1">
                      <span className="text-sm">Valor Líquido</span>
                      <span className="text-2xl text-emerald-600 font-bold">{formatBRL(saleDetail.totalAmount)}</span>
                    </div>
                  </CardContent>
                </Card>

                {/* Receivables/Installments (Contas a Receber) */}
                <Card className="border border-slate-200 shadow-sm overflow-hidden">
                  <div className="bg-slate-50 px-4 py-3 border-b border-slate-200">
                    <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-1.5">
                      <CreditCard className="w-4 h-4 text-emerald-600" />
                      Contas a Receber Gerados
                    </h4>
                  </div>
                  <CardContent className="p-4">
                    {saleDetail.receivables.length === 0 ? (
                      <div className="text-xs text-slate-400 bg-slate-50/50 border border-slate-150 rounded-xl p-4 text-center">
                        Nenhum lançamento de recebível vinculado a esta venda.
                      </div>
                    ) : (
                      <div className="space-y-3">
                        {saleDetail.receivables.map((rec) => (
                          <div key={rec.id} className="flex justify-between items-center p-2.5 bg-slate-50/50 border border-slate-100 rounded-xl text-xs">
                            <div>
                              <span className="font-bold text-slate-800">{rec.installmentNumber}ª Parcela</span>
                              <span className="block text-[10px] text-slate-400 mt-0.5">Vencimento: {formatDateOnly(rec.dueDate)}</span>
                            </div>
                            <div className="text-right">
                              <span className="font-bold text-slate-800 block">{formatBRL(rec.originalAmount)}</span>
                              <Badge className={
                                rec.status.toLowerCase() === "paid"
                                  ? "bg-emerald-50 text-emerald-700 border border-emerald-200 text-[9px] px-1.5 py-0"
                                  : "bg-amber-50 text-amber-700 border border-amber-200 text-[9px] px-1.5 py-0"
                              }>
                                {rec.status.toLowerCase() === "paid" ? "Paga" : "Aberta"}
                              </Badge>
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </CardContent>
                </Card>

                {/* Inventory / Stock Movements log */}
                {saleDetail.stockMovements.length > 0 && (
                  <Card className="border border-slate-200 shadow-sm overflow-hidden">
                    <div className="bg-slate-50 px-4 py-3 border-b border-slate-200">
                      <h4 className="text-xs font-bold uppercase tracking-wider text-slate-500 flex items-center gap-1.5">
                        <Activity className="w-4 h-4 text-purple-600" />
                        Baixa de Estoque
                      </h4>
                    </div>
                    <CardContent className="p-4">
                      <div className="bg-purple-50/30 border border-purple-100 rounded-xl p-3 text-xs text-purple-800">
                        Há <b>{saleDetail.stockMovements.length} movimentação(ões)</b> registrada(s) na auditoria de estoque para dar baixa nos produtos comprados.
                      </div>
                    </CardContent>
                  </Card>
                )}
              </div>
            </div>
          )}

          <div className="flex justify-end gap-3 mt-4 pt-4 border-t border-slate-100">
            <Button
              variant="outline"
              className="bg-white border-slate-200 hover:bg-slate-50 text-slate-700 rounded-xl text-xs px-4"
              onClick={() => setSelectedSaleId(null)}
            >
              Fechar Detalhes
            </Button>
            {saleDetail && (saleDetail.status.toLowerCase() === "completed" || saleDetail.status.toLowerCase() === "concluida") && (
              <Button
                className="bg-orange-500 hover:bg-orange-600 text-white rounded-xl flex items-center gap-1.5 text-xs px-4"
                onClick={handlePrintCupom}
              >
                <Printer className="w-4.5 h-4.5" />
                Imprimir Cupom
              </Button>
            )}
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
