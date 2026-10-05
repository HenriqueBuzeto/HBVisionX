"use client";

import React, { useEffect, useRef, useState } from "react";
import "@mescius/activereportsjs/styles/ar-js-ui.css";
import "@mescius/activereportsjs/styles/ar-js-viewer.css";
import { Viewer } from "@mescius/activereportsjs-react";
import { Core } from "@mescius/activereportsjs";
import { AnyReportData } from "./types";
import { AlertCircle, Loader2 } from "lucide-react";

interface EnterpriseReportViewerProps {
  reportUri?: string;
  data: AnyReportData;
  onError?: (err: Error) => void;
}

export default function EnterpriseReportViewer({
  reportUri = "/reports/sales-summary.rdlx-json",
  data,
  onError
}: EnterpriseReportViewerProps) {
  const viewerRef = useRef<any>(null);
  const [loading, setLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  useEffect(() => {
    // Configure license key if provided in environment (evaluation mode by default)
    const licenseKey = process.env.NEXT_PUBLIC_ACTIVEREPORTSJS_LICENSE_KEY;
    if (licenseKey && typeof (Core as any).setLicenseKey === "function") {
      (Core as any).setLicenseKey(licenseKey);
    }
  }, []);

  useEffect(() => {
    let isCancelled = false;

    async function loadReportIntoViewer() {
      if (!viewerRef.current) return;
      setLoading(true);
      setErrorMessage(null);

      try {
        const viewerInstance = viewerRef.current.Viewer;
        if (!viewerInstance) return;

        // Fetch report definition
        const res = await fetch(reportUri);
        if (!res.ok) {
          throw new Error(`Falha ao carregar definição do relatório (${res.status} ${res.statusText})`);
        }
        const reportDefinition = await res.json();

        let parameters: any[] = [];

        if (data.type === "stock-position") {
          // Bind Stock Position Data
          const stockRows = data.rows.map((r) => ({
            sku: r.sku,
            productName: r.productName,
            brandName: r.brandName,
            branchName: r.branchName,
            warehouseName: r.warehouseName,
            physical: String(r.physical),
            reserved: String(r.reserved),
            available: String(r.available),
            minStock: String(r.minStock),
            averageCostFormatted: data.canViewCost && r.averageCost != null
              ? new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(r.averageCost)
              : "Sigiloso",
            inventoryValueFormatted: data.canViewCost && r.inventoryValue != null
              ? new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(r.inventoryValue)
              : "Sigiloso"
          }));

          parameters = [
            { name: "Title", values: [data.metadata.title || "Posição de Estoque"] },
            { name: "TenantName", values: [data.metadata.tenantName || "Ótica ERP"] },
            { name: "BranchScope", values: [data.filters.branchLabel || "Todas as filiais"] },
            { name: "StatusFilter", values: [data.filters.statusLabel || "TODOS"] },
            { name: "GeneratedAt", values: [data.metadata.generatedAt || new Date().toLocaleString("pt-BR")] }
          ];

          reportDefinition.DataSources = [
            {
              Name: "StockReportData",
              ConnectionProperties: {
                DataProvider: "JSON",
                ConnectString: "jsondata=" + JSON.stringify({ StockRows: stockRows })
              }
            }
          ];

          if (reportDefinition.DataSets && reportDefinition.DataSets[0]) {
            reportDefinition.DataSets[0].Query = {
              DataSourceName: "StockReportData",
              CommandText: "$.StockRows[*]"
            };
          }
        } else if (data.type === "dre-statement") {
          const dreData = data;
          let warningText = "";
          if (dreData.overallStatus !== "COMPLETE") {
            const reasonsList = dreData.reasons.length > 0 ? ` (${dreData.reasons.join(", ")})` : "";
            warningText = `Atenção: DRE ${dreData.overallStatus} — Cobertura de CMV Histórico: ${dreData.coverage.costCoveragePercent.toFixed(1)}% | Despesas Classificadas: ${dreData.coverage.expenseClassificationPercent.toFixed(1)}%${reasonsList}`;
          }

          const dreLines = (dreData.lines || []).map((l) => {
            let formattedVal = "-";
            if (l.status === "UNAVAILABLE") {
              formattedVal = "Não Disponível";
            } else if (!dreData.canViewCost && (l.code.startsWith("2.") || l.code.startsWith("3.") || l.code.startsWith("4.") || l.code.startsWith("5.") || l.code.startsWith("6."))) {
              formattedVal = "Sigiloso";
            } else if (l.value != null) {
              const absVal = Math.abs(l.value);
              const formattedAbs = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(absVal);
              if (l.value < 0 || (l.level >= 2 && l.code.startsWith("1.2")) || l.code.startsWith("2.") || l.code.startsWith("4.")) {
                formattedVal = `(${formattedAbs})`;
              } else {
                formattedVal = formattedAbs;
              }
            } else {
              formattedVal = "R$ 0,00";
            }

            const percStr = l.percentage != null ? `${l.percentage.toFixed(1)}%` : "-";

            return {
              code: l.code,
              label: l.label,
              level: l.level,
              status: l.status,
              formattedValue: formattedVal,
              percentageFormatted: percStr,
              isSubtotal: l.isSubtotal,
              isTotal: l.isTotal
            };
          });

          parameters = [
            { name: "Title", values: [dreData.metadata.title || "Demonstrativo de Resultado do Exercício (DRE)"] },
            { name: "TenantName", values: [dreData.metadata.tenantName || "Ótica ERP"] },
            { name: "BranchScope", values: [dreData.metadata.branchScope || "Todas as filiais"] },
            { name: "Basis", values: [dreData.metadata.basis || "Competência Gerencial"] },
            { name: "Period", values: [`${dreData.metadata.startDate} até ${dreData.metadata.endDate}`] },
            { name: "GeneratedAt", values: [dreData.metadata.generatedAt || new Date().toLocaleString("pt-BR")] },
            { name: "OverallStatus", values: [dreData.overallStatus] },
            { name: "CoverageWarning", values: [warningText] }
          ];

          reportDefinition.DataSources = [
            {
              Name: "DreReportData",
              ConnectionProperties: {
                DataProvider: "JSON",
                ConnectString: "jsondata=" + JSON.stringify({ DreLines: dreLines })
              }
            }
          ];

          if (reportDefinition.DataSets && reportDefinition.DataSets[0]) {
            reportDefinition.DataSets[0].Query = {
              DataSourceName: "DreReportData",
              CommandText: "$.DreLines[*]"
            };
          }
        } else {
          // Format authorized data for Sales Summary
          const salesData = data as any;
          const kpisDataset = [
            {
              totalSoldFormatted: new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(salesData.kpis.totalSold),
              salesCount: String(salesData.kpis.salesCount),
              avgTicketFormatted: new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(salesData.kpis.averageTicket),
              discountsFormatted: new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(salesData.kpis.totalDiscounts),
              marginLabel: salesData.canViewCost && salesData.kpis.grossMargin != null ? `${salesData.kpis.grossMargin.toFixed(1)}%` : "Sigiloso"
            }
          ];

          const groupedDataset = (salesData.groupedData ?? []).map((row: any) => ({
            dimensionKey: row.dimensionKey || "Não Informado / Geral",
            quantity: row.quantity,
            revenueFormatted: new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(row.revenue),
            costFormatted: salesData.canViewCost && row.cost != null ? new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(row.cost) : "Sigiloso",
            marginFormatted: salesData.canViewCost && row.margin != null ? `${row.margin.toFixed(1)}%` : "Sigiloso",
            sharePercentFormatted: `${row.sharePercent.toFixed(1)}%`
          }));

          parameters = [
            { name: "Title", values: [salesData.metadata.title || "Relatório Comercial Consolidado"] },
            { name: "TenantName", values: [salesData.metadata.tenantName || "Ótica ERP"] },
            { name: "BranchName", values: [salesData.metadata.branchName || "Todas as filiais"] },
            { name: "Period", values: [salesData.filters.periodLabel || "Todo o período"] },
            { name: "GroupByLabel", values: [salesData.filters.groupByLabel || "Nenhum"] },
            { name: "GeneratedAt", values: [salesData.metadata.generatedAt || new Date().toLocaleString("pt-BR")] }
          ];

          reportDefinition.DataSources = [
            {
              Name: "ReportData",
              ConnectionProperties: {
                DataProvider: "JSON",
                ConnectString: "jsondata=" + JSON.stringify({ Kpis: kpisDataset, GroupedData: groupedDataset })
              }
            }
          ];

          if (reportDefinition.DataSets) {
            reportDefinition.DataSets[0].Query = {
              DataSourceName: "ReportData",
              CommandText: "$.Kpis[*]"
            };
            if (reportDefinition.DataSets[1]) {
              reportDefinition.DataSets[1].Query = {
                DataSourceName: "ReportData",
                CommandText: "$.GroupedData[*]"
              };
            }
          }
        }

        if (!isCancelled) {
          await viewerInstance.open(reportDefinition);
          await viewerInstance.setParameters(parameters);
          setLoading(false);
        }
      } catch (err: any) {
        if (!isCancelled) {
          const userFriendly = err.message || "Erro desconhecido ao renderizar documento de relatório";
          setErrorMessage(userFriendly);
          setLoading(false);
          onError?.(err);
        }
      }
    }

    loadReportIntoViewer();

    return () => {
      isCancelled = true;
    };
  }, [reportUri, data, onError]);

  if (errorMessage) {
    return (
      <div className="flex flex-col items-center justify-center p-8 bg-destructive/5 rounded-xl border border-destructive/20 text-center">
        <AlertCircle className="h-8 w-8 text-destructive mb-2" />
        <h3 className="text-sm font-semibold text-foreground">Não foi possível carregar a visualização</h3>
        <p className="text-xs text-muted-foreground mt-1 max-w-md">{errorMessage}</p>
      </div>
    );
  }

  return (
    <div className="relative w-full h-[720px] rounded-xl overflow-hidden border border-border bg-background shadow-inner">
      {loading && (
        <div className="absolute inset-0 z-20 flex flex-col items-center justify-center bg-background/80 backdrop-blur-sm">
          <Loader2 className="h-7 w-7 animate-spin text-orange-600 mb-2" />
          <p className="text-xs font-medium text-foreground">Gerando documento de relatório no motor ActiveReportsJS...</p>
        </div>
      )}
      <Viewer ref={viewerRef} />
    </div>
  );
}
