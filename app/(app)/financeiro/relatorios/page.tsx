"use client";

import { useEffect, useState, useCallback } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { 
  FileText, 
  Download, 
  Filter, 
  Search, 
  Calendar, 
  Building2, 
  RefreshCw, 
  CheckCircle2, 
  AlertTriangle, 
  TrendingUp, 
  CreditCard, 
  DollarSign, 
  Users, 
  FileSpreadsheet, 
  Printer,
  ChevronLeft,
  ChevronRight,
  ShieldCheck
} from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";

type ReportTypeKey = 'aging-receivables' | 'aging-payables' | 'cash-flow' | 'dre' | 'commissions' | 'profitability' | 'card-reconciliation';

interface ReportMeta {
  key: ReportTypeKey;
  title: string;
  category: string;
  description: string;
  icon: any;
  endpoint: string;
}

const REPORTS_CATALOG: ReportMeta[] = [
  {
    key: 'aging-receivables',
    title: 'Aging de Contas a Receber',
    category: 'Inadimplência & Cobrança',
    description: 'Análise por faixa de vencimento (Current, 1-30d, 31-60d, 61-90d, 90d+) das contas a receber de clientes.',
    icon: ClockIcon,
    endpoint: '/api/financial/reports/aging-receivables'
  },
  {
    key: 'aging-payables',
    title: 'Aging de Contas a Pagar',
    category: 'Passivos & Fornecedores',
    description: 'Análise de títulos a pagar por faixas de atraso e vencimentos futuros para fornecedores.',
    icon: AlertTriangle,
    endpoint: '/api/financial/reports/aging-payables'
  },
  {
    key: 'cash-flow',
    title: 'Fluxo de Caixa Consolidado',
    category: 'Tesouraria',
    description: 'Demonstrativo de entradas, saídas, resultado diário e saldo acumulado projetado.',
    icon: TrendingUp,
    endpoint: '/api/financial/reports/cash-flow'
  },
  {
    key: 'dre',
    title: 'DRE Gerencial',
    category: 'Resultados & DRE',
    description: 'Demonstrativo do Resultado do Exercício com apuração estruturada de Receita, EBITDA e Lucro Líquido.',
    icon: FileText,
    endpoint: '/api/financial/reports/dre'
  },
  {
    key: 'commissions',
    title: 'Produção Comercial & Comissões',
    category: 'Comercial & Equipe',
    description: 'Acompanhamento de volume de vendas, ticket médio, comissões e percentual de atingimento de metas.',
    icon: Users,
    endpoint: '/api/financial/reports/commissions'
  },
  {
    key: 'profitability',
    title: 'Rentabilidade de Vendas & Produtos',
    category: 'Rentabilidade & Margem',
    description: 'Análise de receita, CPV Histórico de baixa de estoque e margem bruta por venda, produto e categoria.',
    icon: DollarSign,
    endpoint: '/api/financial/reports/profitability'
  },
  {
    key: 'card-reconciliation',
    title: 'Conciliação de Cartões',
    category: 'Operacional & Taxas',
    description: 'Confronto de autorizações, NSUs, parcelas, liquidações e divergências de taxas de cartão.',
    icon: CreditCard,
    endpoint: '/api/financial/reports/card-reconciliation'
  }
];

function ClockIcon(props: any) {
  return <DollarSign {...props} />;
}

export default function FinancialReportsHubPage() {
  const [activeReportKey, setActiveReportKey] = useState<ReportTypeKey>('aging-receivables');
  const [loading, setLoading] = useState(false);
  const [exporting, setExporting] = useState<'csv' | 'xlsx' | 'pdf' | null>(null);

  // Filter States
  const [startDate, setStartDate] = useState<string>('');
  const [endDate, setEndDate] = useState<string>('');
  const [searchTerm, setSearchTerm] = useState<string>('');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [pageNumber, setPageNumber] = useState<number>(1);
  const [pageSize, setPageSize] = useState<number>(50);

  // Data States
  const [reportData, setReportData] = useState<any>(null);

  const activeReport = REPORTS_CATALOG.find(r => r.key === activeReportKey)!;

  const fetchReportData = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append('startDate', startDate);
      if (endDate) params.append('endDate', endDate);
      if (searchTerm) params.append('searchTerm', searchTerm);
      if (statusFilter && statusFilter !== 'all') params.append('status', statusFilter);
      params.append('pageNumber', pageNumber.toString());
      params.append('pageSize', pageSize.toString());

      const url = `${activeReport.endpoint}?${params.toString()}`;
      const response = await fetch(url, {
        headers: {
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}`
        }
      });

      if (!response.ok) {
        throw new Error(`Erro ao carregar relatório (${response.status})`);
      }

      const data = await response.json();
      setReportData(data);
    } catch (err: any) {
      toast.error(err.message || "Erro ao consultar dados do relatório");
    } finally {
      setLoading(false);
    }
  }, [activeReportKey, activeReport.endpoint, startDate, endDate, searchTerm, statusFilter, pageNumber, pageSize]);

  useEffect(() => {
    fetchReportData();
  }, [fetchReportData]);

  const handleExport = async (format: 'csv' | 'xlsx' | 'pdf') => {
    setExporting(format);
    try {
      const params = new URLSearchParams();
      params.append('format', format);
      if (startDate) params.append('startDate', startDate);
      if (endDate) params.append('endDate', endDate);
      if (searchTerm) params.append('searchTerm', searchTerm);
      if (statusFilter && statusFilter !== 'all') params.append('status', statusFilter);

      const exportEndpoint = `${activeReport.endpoint}/export?${params.toString()}`;
      const response = await fetch(exportEndpoint, {
        headers: {
          'Authorization': `Bearer ${localStorage.getItem('token') || ''}`
        }
      });

      if (!response.ok) {
        throw new Error(`Falha no download da exportação (${response.status})`);
      }

      if (format === 'pdf') {
        const htmlText = await response.text();
        const printWindow = window.open('', '_blank');
        if (printWindow) {
          printWindow.document.write(htmlText);
          printWindow.document.close();
          printWindow.focus();
        } else {
          toast.success("Visualização impressa gerada. Verifique se o pop-up foi bloqueado.");
        }
      } else {
        const blob = await response.blob();
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        const ext = format === 'xlsx' ? 'xlsx' : 'csv';
        a.download = `${activeReportKey}_${new Date().toISOString().slice(0,10)}.${ext}`;
        document.body.appendChild(a);
        a.click();
        window.URL.revokeObjectURL(url);
        a.remove();
        toast.success(`Download do relatório ${format.toUpperCase()} concluído com sucesso!`);
      }
    } catch (err: any) {
      toast.error(err.message || "Erro ao exportar arquivo de relatório");
    } finally {
      setExporting(null);
    }
  };

  return (
    <div className="space-y-6 pb-12">
      {/* Header */}
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Financeiro", href: "/financeiro" },
              { label: "Reporting Hub", href: "/financeiro/relatorios" },
            ]}
          />
          <PageTitle
            title="Hub de Relatórios Financeiros & Auditoria"
            description="Painel único para consulta analítica, consolidação de KPIs e geração server-side auditada (CSV/PDF)."
          />
        </div>
        <div className="flex items-center gap-2">
          <Badge variant="outline" className="border-emerald-500/30 text-emerald-600 dark:text-emerald-400 bg-emerald-500/10 px-3 py-1.5 flex items-center gap-1.5 font-medium">
            <ShieldCheck className="h-4 w-4" />
            Audit Log Server-Side Ativo
          </Badge>
        </div>
      </div>

      {/* Catalog Cards Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
        {REPORTS_CATALOG.map((report) => {
          const Icon = report.icon;
          const isSelected = report.key === activeReportKey;

          return (
            <Card
              key={report.key}
              className={`cursor-pointer transition-all border ${
                isSelected 
                  ? "border-primary bg-primary/5 ring-2 ring-primary/20 shadow-md" 
                  : "border-border/60 hover:border-primary/50 hover:bg-accent/40"
              }`}
              onClick={() => {
                setActiveReportKey(report.key);
                setPageNumber(1);
              }}
            >
              <CardHeader className="p-4 pb-2">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">
                    {report.category}
                  </span>
                  <div className={`p-2 rounded-lg ${isSelected ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground"}`}>
                    <Icon className="h-4 w-4" />
                  </div>
                </div>
                <CardTitle className="text-base mt-1">{report.title}</CardTitle>
              </CardHeader>
              <CardContent className="p-4 pt-1">
                <CardDescription className="text-xs line-clamp-2 leading-relaxed">
                  {report.description}
                </CardDescription>
              </CardContent>
            </Card>
          );
        })}
      </div>

      {/* Main Workspace for Active Report */}
      <Card className="border-border/80 shadow-sm">
        <CardHeader className="border-b border-border/60 bg-muted/20 pb-4">
          <div className="flex flex-col md:flex-row md:items-center md:justify-between gap-4">
            <div>
              <div className="flex items-center gap-2">
                <Badge variant="secondary" className="font-semibold">{activeReport.category}</Badge>
                <h2 className="text-lg font-bold tracking-tight">{activeReport.title}</h2>
              </div>
              <p className="text-xs text-muted-foreground mt-1">{activeReport.description}</p>
            </div>
            
            {/* Export Actions */}
            <div className="flex items-center gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={() => handleExport('csv')}
                disabled={exporting !== null}
                className="gap-2 text-xs font-medium"
              >
                <FileSpreadsheet className="h-4 w-4 text-emerald-600" />
                {exporting === 'csv' ? "Gerando CSV..." : "Exportar CSV"}
              </Button>

              <Button
                variant="outline"
                size="sm"
                onClick={() => handleExport('xlsx')}
                disabled={exporting !== null}
                className="gap-2 text-xs font-medium border-emerald-600/30 text-emerald-700 dark:text-emerald-400 bg-emerald-500/10 hover:bg-emerald-500/20"
              >
                <FileSpreadsheet className="h-4 w-4 text-emerald-600" />
                {exporting === 'xlsx' ? "Gerando Excel..." : "Exportar XLSX"}
              </Button>

              <Button
                variant="default"
                size="sm"
                onClick={() => handleExport('pdf')}
                disabled={exporting !== null}
                className="gap-2 text-xs font-medium"
              >
                <Printer className="h-4 w-4" />
                {exporting === 'pdf' ? "Gerando PDF..." : "Imprimir / PDF Server-Side"}
              </Button>
            </div>
          </div>

          {/* Unified Filter Bar */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3 mt-4 pt-4 border-t border-border/40">
            <div className="relative">
              <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar palavra-chave..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="pl-8 text-xs h-9"
              />
            </div>

            <div className="flex items-center gap-2">
              <Calendar className="h-4 w-4 text-muted-foreground shrink-0" />
              <Input
                type="date"
                value={startDate}
                onChange={(e) => setStartDate(e.target.value)}
                className="text-xs h-9"
                placeholder="Data Inicial"
              />
            </div>

            <div className="flex items-center gap-2">
              <Calendar className="h-4 w-4 text-muted-foreground shrink-0" />
              <Input
                type="date"
                value={endDate}
                onChange={(e) => setEndDate(e.target.value)}
                className="text-xs h-9"
                placeholder="Data Final"
              />
            </div>

            <Select value={statusFilter} onValueChange={setStatusFilter}>
              <SelectTrigger className="text-xs h-9">
                <SelectValue placeholder="Status" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todos os Status</SelectItem>
                <SelectItem value="OPEN">Pendente / Aberto</SelectItem>
                <SelectItem value="OVERDUE">Vencido</SelectItem>
                <SelectItem value="PAID">Pago / Quitado</SelectItem>
                <SelectItem value="CANCELED">Cancelado</SelectItem>
              </SelectContent>
            </Select>

            <Button
              variant="secondary"
              size="sm"
              onClick={() => {
                setPageNumber(1);
                fetchReportData();
              }}
              disabled={loading}
              className="h-9 text-xs font-medium gap-2"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${loading ? "animate-spin" : ""}`} />
              Aplicar Filtros
            </Button>
          </div>
        </CardHeader>

        <CardContent className="p-6">
          {/* Summary KPIs Banner */}
          {loading && !reportData ? (
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4 mb-6">
              <Skeleton className="h-20 w-full" />
              <Skeleton className="h-20 w-full" />
              <Skeleton className="h-20 w-full" />
              <Skeleton className="h-20 w-full" />
            </div>
          ) : reportData?.summary ? (
            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6 gap-3 mb-6 bg-accent/30 p-4 rounded-xl border border-border/50">
              {Object.entries(reportData.summary).map(([key, val]: [string, any]) => {
                if (key === 'totalRecords') return null;
                const formattedKey = key
                  .replace(/([A-Z])/g, ' $1')
                  .replace(/^./, str => str.toUpperCase());

                const isCurrency = typeof val === 'number' && !key.toLowerCase().includes('count') && !key.toLowerCase().includes('records') && !key.toLowerCase().includes('percent');

                return (
                  <div key={key} className="bg-background/80 p-3 rounded-lg border border-border/40">
                    <span className="text-[10px] font-semibold uppercase text-muted-foreground block truncate">
                      {formattedKey}
                    </span>
                    <span className="text-sm font-bold mt-0.5 block text-foreground truncate">
                      {isCurrency ? `R$ ${val.toLocaleString('pt-BR', { minimumFractionDigits: 2 })}` : val?.toString()}
                    </span>
                  </div>
                );
              })}
            </div>
          ) : null}

          {/* Results Table */}
          {loading ? (
            <div className="space-y-2 py-4">
              <Skeleton className="h-8 w-full" />
              <Skeleton className="h-12 w-full" />
              <Skeleton className="h-12 w-full" />
              <Skeleton className="h-12 w-full" />
            </div>
          ) : reportData?.items && reportData.items.length > 0 ? (
            <div>
              <div className="overflow-x-auto border border-border/60 rounded-lg">
                <table className="w-full text-xs text-left">
                  <thead className="bg-muted/80 text-muted-foreground uppercase text-[10px] font-bold tracking-wider">
                    <tr>
                      {Object.keys(reportData.items[0]).slice(0, 8).map(header => (
                        <th key={header} className="p-3">
                          {header.replace(/([A-Z])/g, ' $1')}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border/40">
                    {reportData.items.map((row: any, idx: number) => (
                      <tr key={idx} className="hover:bg-accent/20 transition-colors">
                        {Object.entries(row).slice(0, 8).map(([key, val]: [string, any], cIdx) => (
                          <td key={cIdx} className="p-3 font-medium text-foreground">
                            {typeof val === 'number' && key.toLowerCase().includes('amount') || key.toLowerCase().includes('price') || key.toLowerCase().includes('revenue')
                              ? `R$ ${val.toLocaleString('pt-BR', { minimumFractionDigits: 2 })}`
                              : val?.toString() ?? '-'}
                          </td>
                        ))}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Pagination Bar */}
              <div className="flex items-center justify-between mt-4 pt-2 text-xs text-muted-foreground">
                <div>
                  Exibindo página <b>{reportData.pageNumber}</b> de <b>{reportData.totalPages}</b> ({reportData.totalRecords} registros totais)
                </div>
                <div className="flex items-center gap-2">
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={pageNumber <= 1}
                    onClick={() => setPageNumber(prev => Math.max(1, prev - 1))}
                    className="h-8 px-2"
                  >
                    <ChevronLeft className="h-4 w-4" />
                    Anterior
                  </Button>
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={pageNumber >= reportData.totalPages}
                    onClick={() => setPageNumber(prev => prev + 1)}
                    className="h-8 px-2"
                  >
                    Próximo
                    <ChevronRight className="h-4 w-4" />
                  </Button>
                </div>
              </div>
            </div>
          ) : (
            <div className="text-center py-12 border border-dashed border-border/60 rounded-xl">
              <FileText className="h-10 w-10 text-muted-foreground mx-auto mb-3 opacity-40" />
              <h3 className="text-sm font-semibold">Nenhum registro encontrado</h3>
              <p className="text-xs text-muted-foreground max-w-sm mx-auto mt-1">
                Tente ajustar o período ou alterar os termos do filtro acima para visualizar os dados.
              </p>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
