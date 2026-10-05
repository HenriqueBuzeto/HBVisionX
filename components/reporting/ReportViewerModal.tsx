"use client";

import dynamic from "next/dynamic";
import React from "react";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";
import { AnyReportData } from "./types";
import { FileText, X } from "lucide-react";
import { Skeleton } from "@/components/ui/skeleton";

// Dynamically import EnterpriseReportViewer exclusively on client with SSR disabled
const EnterpriseReportViewer = dynamic(
  () => import("./EnterpriseReportViewer"),
  {
    ssr: false,
    loading: () => (
      <div className="w-full h-[720px] flex flex-col items-center justify-center space-y-3 bg-muted/20 rounded-xl border border-border">
        <Skeleton className="h-10 w-48 rounded-lg" />
        <Skeleton className="h-96 w-full max-w-2xl rounded-xl" />
        <p className="text-xs text-muted-foreground animate-pulse">Carregando visualizador de relatórios formatados...</p>
      </div>
    )
  }
);

interface ReportViewerModalProps {
  isOpen: boolean;
  onClose: () => void;
  reportData: AnyReportData | null;
  reportUri?: string;
}

export function ReportViewerModal({
  isOpen,
  onClose,
  reportData,
  reportUri = "/reports/sales-summary.rdlx-json"
}: ReportViewerModalProps) {
  if (!isOpen || !reportData) return null;

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-5xl w-[96vw] max-h-[94vh] flex flex-col p-6 overflow-hidden">
        <DialogHeader className="flex flex-row items-center justify-between pb-3 border-b border-border space-y-0">
          <div className="flex items-center gap-2">
            <div className="rounded-lg bg-orange-500/10 p-2 text-orange-600 dark:text-orange-400">
              <FileText className="h-5 w-5" />
            </div>
            <div>
              <DialogTitle className="text-base font-bold text-foreground">
                {reportData.metadata.title}
              </DialogTitle>
              <DialogDescription className="text-xs text-muted-foreground">
                Documento formatado oficial (A4) com impressão e exportação via ActiveReportsJS Engine.
              </DialogDescription>
            </div>
          </div>
          <Button
            variant="ghost"
            size="sm"
            onClick={onClose}
            className="h-8 w-8 p-0 rounded-lg hover:bg-muted"
          >
            <X className="h-4 w-4" />
          </Button>
        </DialogHeader>

        <div className="flex-1 overflow-auto py-2">
          <EnterpriseReportViewer
            reportUri={reportUri}
            data={reportData}
          />
        </div>
      </DialogContent>
    </Dialog>
  );
}
