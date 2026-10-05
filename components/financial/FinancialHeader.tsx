"use client";

import React, { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { Star, Download, Printer, FileSpreadsheet, FileText, ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";

interface BreadcrumbItem {
  label: string;
  href?: string;
}

interface FinancialHeaderProps {
  title: string;
  description?: string;
  breadcrumbs: BreadcrumbItem[];
  pageKey: string;
  actions?: React.ReactNode;
  onExport?: (format: "pdf" | "excel" | "print") => void;
}

export const FinancialHeader = React.memo(function FinancialHeader({
  title,
  description,
  breadcrumbs,
  pageKey,
  actions,
  onExport
}: FinancialHeaderProps) {
  const [isFavorite, setIsFavorite] = useState(false);

  useEffect(() => {
    try {
      const favorites = JSON.parse(localStorage.getItem("financial_favorites") || "{}");
      setIsFavorite(!!favorites[pageKey]);
    } catch {
      // ignore
    }
  }, [pageKey]);

  const toggleFavorite = useCallback(() => {
    try {
      const favorites = JSON.parse(localStorage.getItem("financial_favorites") || "{}");
      if (favorites[pageKey]) {
        delete favorites[pageKey];
        setIsFavorite(false);
      } else {
        favorites[pageKey] = { title, href: window.location.pathname };
        setIsFavorite(true);
      }
      localStorage.setItem("financial_favorites", JSON.stringify(favorites));
    } catch {
      // ignore
    }
  }, [pageKey, title]);

  return (
    <header className="flex flex-col gap-2 pb-5 border-b border-border/40 dark:border-white/[0.03] mb-6">
      {/* Breadcrumbs Row */}
      <nav aria-label="Breadcrumb" className="flex items-center gap-1.5 text-[11px] font-medium text-muted-foreground/80">
        {breadcrumbs.map((item, idx) => {
          const isLast = idx === breadcrumbs.length - 1;
          return (
            <React.Fragment key={idx}>
              {item.href && !isLast ? (
                <Link
                  href={item.href}
                  className="hover:text-foreground transition-colors rounded focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none"
                >
                  {item.label}
                </Link>
              ) : (
                <span className={cn(isLast ? "text-foreground font-bold" : "")}>{item.label}</span>
              )}
              {!isLast && <ChevronRight className="h-3 w-3 shrink-0 opacity-70" />}
            </React.Fragment>
          );
        })}
      </nav>

      {/* Main Title Row */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="space-y-1 min-w-0">
          <div className="flex items-center gap-2.5">
            <h1 className="text-xl md:text-2xl font-bold tracking-tight text-foreground select-none">{title}</h1>
            <button
              onClick={toggleFavorite}
              aria-label={isFavorite ? "Remover dos favoritos" : "Adicionar aos favoritos"}
              className="text-muted-foreground/40 hover:text-amber-500 active:scale-95 transition-all p-1 rounded-full focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none"
            >
              <Star className={cn("h-5 w-5 transition-transform duration-200", isFavorite ? "fill-amber-400 text-amber-400 scale-105" : "")} />
            </button>
          </div>
          {description && (
            <p className="text-xs md:text-sm text-muted-foreground leading-normal max-w-2xl select-none">{description}</p>
          )}
        </div>

        {/* Action Buttons */}
        <div className="flex items-center gap-2.5 shrink-0 flex-wrap">
          {actions}
          
          {onExport && (
            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button
                  variant="outline"
                  size="sm"
                  aria-label="Menu de exportação de dados"
                  className="h-9 gap-1.5 rounded-full text-xs font-semibold px-4 border-border dark:border-white/[0.08] hover:bg-muted focus-visible:ring-2 focus-visible:ring-primary"
                >
                  <Download className="h-3.5 w-3.5" />
                  Exportar
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="rounded-xl border border-border bg-popover p-1 text-xs">
                <DropdownMenuItem onClick={() => onExport("excel")} className="gap-2 rounded-lg cursor-pointer text-xs">
                  <FileSpreadsheet className="h-4 w-4 text-emerald-500" />
                  Planilha Excel
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => onExport("pdf")} className="gap-2 rounded-lg cursor-pointer text-xs">
                  <FileText className="h-4 w-4 text-rose-500" />
                  Relatório PDF
                </DropdownMenuItem>
                <DropdownMenuItem onClick={() => onExport("print")} className="gap-2 rounded-lg cursor-pointer text-xs">
                  <Printer className="h-4 w-4 text-primary" />
                  Imprimir
                </DropdownMenuItem>
              </DropdownMenuContent>
            </DropdownMenu>
          )}
        </div>
      </div>
    </header>
  );
});
