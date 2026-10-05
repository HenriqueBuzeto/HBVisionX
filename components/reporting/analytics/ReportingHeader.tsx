"use client";

import React from "react";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import {
  FileText,
  Download,
  RefreshCcw,
  Bookmark,
  ShieldCheck,
  Clock,
  ChevronDown
} from "lucide-react";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
  DropdownMenuSeparator
} from "@/components/ui/dropdown-menu";
import { Badge } from "@/components/ui/badge";

interface ReportingHeaderProps {
  breadcrumbs: Array<{ label: string; href?: string }>;
  title: string;
  description: string;
  freshnessText?: string;
  coverageStatus?: "COMPLETE" | "PARTIAL" | "UNAVAILABLE";
  coverageText?: string;
  loading?: boolean;
  onRefresh: () => void;
  onOpenReportModal?: () => void;
  onExportCsv?: () => void;
  onSaveView?: () => void;
  hasOfficialReport?: boolean;
}

export function ReportingHeader({
  breadcrumbs,
  title,
  description,
  freshnessText = "Atualizado recentemente",
  coverageStatus = "COMPLETE",
  coverageText,
  loading = false,
  onRefresh,
  onOpenReportModal,
  onExportCsv,
  onSaveView,
  hasOfficialReport = true
}: ReportingHeaderProps) {
  return (
    <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between border-b border-border/60 pb-4">
      {/* Title & Context */}
      <div className="space-y-1.5 min-w-0">
        <Breadcrumbs items={breadcrumbs} />
        <div className="flex flex-wrap items-center gap-3">
          <h1 className="text-xl sm:text-2xl font-bold tracking-tight text-foreground">
            {title}
          </h1>

          {/* Freshness Badge */}
          <div className="flex items-center gap-1.5 text-xs text-muted-foreground bg-muted/60 px-2.5 py-0.5 rounded-md border border-border/40">
            <Clock className="h-3 w-3 text-muted-foreground/80" />
            <span>{freshnessText}</span>
          </div>

          {/* Coverage Status */}
          {coverageStatus && (
            <Badge
              variant="outline"
              className={`text-[11px] font-medium uppercase tracking-wider py-0.5 px-2 ${
                coverageStatus === "COMPLETE"
                  ? "border-emerald-500/30 text-emerald-600 dark:text-emerald-400 bg-emerald-500/5"
                  : coverageStatus === "PARTIAL"
                  ? "border-amber-500/30 text-amber-600 dark:text-amber-400 bg-amber-500/5"
                  : "border-rose-500/30 text-rose-600 dark:text-rose-400 bg-rose-500/5"
              }`}
              title={coverageText}
            >
              {coverageStatus === "COMPLETE" && "Cobertura Completa"}
              {coverageStatus === "PARTIAL" && "Cobertura Parcial"}
              {coverageStatus === "UNAVAILABLE" && "Indisponível"}
            </Badge>
          )}
        </div>
        <p className="text-xs sm:text-sm text-muted-foreground max-w-3xl line-clamp-2">
          {description}
        </p>
      </div>

      {/* Enterprise Actions */}
      <div className="flex items-center gap-2 self-start sm:self-center shrink-0">
        <Button
          variant="outline"
          size="sm"
          onClick={onRefresh}
          disabled={loading}
          className="h-8 gap-1.5 rounded-lg border-border/80 bg-background/50 px-3 text-xs font-medium hover:bg-muted/50"
          title="Recarregar dados do backend"
        >
          <RefreshCcw className={`h-3.5 w-3.5 ${loading ? "animate-spin" : ""}`} />
          <span>Atualizar</span>
        </Button>

        {onSaveView && (
          <Button
            variant="outline"
            size="sm"
            onClick={onSaveView}
            className="h-8 gap-1.5 rounded-lg border-border/80 bg-background/50 px-3 text-xs font-medium hover:bg-muted/50"
            title="Salvar visão atual de filtros"
          >
            <Bookmark className="h-3.5 w-3.5 text-muted-foreground" />
            <span className="hidden md:inline">Salvar visão</span>
          </Button>
        )}

        {/* Export / Official Report Dropdown */}
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button
              variant="outline"
              size="sm"
              className="h-8 gap-1.5 rounded-lg border-border/80 bg-background/50 px-3 text-xs font-medium hover:bg-muted/50"
            >
              <Download className="h-3.5 w-3.5 text-muted-foreground" />
              <span>Exportar</span>
              <ChevronDown className="h-3 w-3 opacity-60" />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end" className="w-52">
            {onExportCsv && (
              <DropdownMenuItem onClick={onExportCsv} className="text-xs cursor-pointer">
                <Download className="h-3.5 w-3.5 mr-2 text-muted-foreground" />
                Exportar Dados em CSV
              </DropdownMenuItem>
            )}
            {hasOfficialReport && onOpenReportModal && (
              <>
                <DropdownMenuSeparator />
                <DropdownMenuItem onClick={onOpenReportModal} className="text-xs cursor-pointer text-orange-600 dark:text-orange-400 font-medium">
                  <FileText className="h-3.5 w-3.5 mr-2 text-orange-500" />
                  Relatório ActiveReportsJS (PDF/XLSX)
                </DropdownMenuItem>
              </>
            )}
          </DropdownMenuContent>
        </DropdownMenu>

        {hasOfficialReport && onOpenReportModal && (
          <Button
            size="sm"
            onClick={onOpenReportModal}
            className="h-8 gap-1.5 rounded-lg bg-orange-600 hover:bg-orange-700 text-white px-3.5 text-xs font-semibold shadow-sm"
          >
            <FileText className="h-3.5 w-3.5" />
            <span>Relatório Oficial</span>
          </Button>
        )}
      </div>
    </div>
  );
}
