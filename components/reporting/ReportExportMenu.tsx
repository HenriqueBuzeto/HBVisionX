"use client";

import React from "react";
import { Button } from "@/components/ui/button";
import { Download, FileSpreadsheet, FileText } from "lucide-react";

interface ReportExportMenuProps {
  onExportCsv?: () => void;
  onExportXlsx?: () => void;
  onOpenViewer?: () => void;
  disabled?: boolean;
}

export function ReportExportMenu({
  onExportCsv,
  onExportXlsx,
  onOpenViewer,
  disabled
}: ReportExportMenuProps) {
  return (
    <div className="flex items-center gap-2">
      {onOpenViewer && (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={onOpenViewer}
          disabled={disabled}
          className="border-orange-500/30 text-orange-600 hover:bg-orange-500/10 hover:text-orange-700 dark:text-orange-400 font-semibold"
        >
          <FileText className="h-4 w-4 mr-1.5" />
          Visualizar / Imprimir Relatório
        </Button>
      )}

      {onExportCsv && (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={onExportCsv}
          disabled={disabled}
          className="border-border text-muted-foreground hover:text-foreground"
        >
          <Download className="h-4 w-4 mr-1.5" />
          CSV
        </Button>
      )}

      {onExportXlsx && (
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={onExportXlsx}
          disabled={disabled}
          className="border-border text-muted-foreground hover:text-foreground"
        >
          <FileSpreadsheet className="h-4 w-4 mr-1.5" />
          XLSX
        </Button>
      )}
    </div>
  );
}
