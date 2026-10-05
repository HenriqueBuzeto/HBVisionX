"use client";

import React, { useState, useEffect } from "react";
import { ShieldAlert, AlertOctagon, Terminal } from "lucide-react";
import { Badge } from "@/components/ui/badge";

interface IntegrityIssue {
  issueType: "BALANCE_MISMATCH" | "NEGATIVE_BUCKET" | "DUPLICATE_BALANCE" | "ORPHAN_MOVEMENT" | "CROSS_TENANT_REFERENCE";
  severity: "CRITICAL" | "HIGH" | "MEDIUM" | "LOW";
  description: string;
  referenceId?: string;
  referenceType?: string;
  contextData?: any;
}

export default function TechnicalAuditPage() {
  const [issues, setIssues] = useState<IntegrityIssue[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    async function loadIssues() {
      try {
        const response = await fetch("/api/stock-audit/technical");
        if (response.ok) {
          const data = await response.json();
          setIssues(data);
        } else if (response.status === 403) {
          // Handled by generic error or RBAC boundaries
          console.warn("User does not have technical audit permissions");
        }
      } catch (err) {
        console.error("Failed to load technical audit", err);
      } finally {
        setIsLoading(false);
      }
    }
    loadIssues();
  }, []);

  const getSeverityColor = (severity: string) => {
    switch (severity) {
      case "CRITICAL": return "bg-red-500/10 text-red-500 border-red-500/20";
      case "HIGH": return "bg-orange-500/10 text-orange-500 border-orange-500/20";
      case "MEDIUM": return "bg-yellow-500/10 text-yellow-500 border-yellow-500/20";
      default: return "bg-slate-500/10 text-slate-500 border-slate-500/20";
    }
  };

  return (
    <div className="p-8 max-w-7xl mx-auto space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-3xl font-bold tracking-tight flex items-center gap-2">
            <Terminal className="w-8 h-8 text-indigo-500" />
            Integrity Checker
          </h1>
          <p className="text-muted-foreground mt-1">
            Auditoria técnica profunda. Validação assíncrona entre o Ledger de Movimentações e a Tabela de Saldos (Buckets).
          </p>
        </div>
      </div>

      <div className="grid gap-4 mt-8">
        {isLoading ? (
          <div className="p-8 text-center text-muted-foreground font-mono">Executando verificação de integridade...</div>
        ) : issues.length === 0 ? (
          <div className="p-12 border rounded-xl border-dashed flex flex-col items-center justify-center text-center bg-green-500/5">
            <div className="w-16 h-16 bg-green-500/10 text-green-500 rounded-full flex items-center justify-center mb-4">
              <ShieldAlert className="w-8 h-8" />
            </div>
            <h3 className="text-lg font-medium font-mono">Ledger 100% Íntegro</h3>
            <p className="text-muted-foreground mt-2 max-w-sm">
              A soma de todos os movimentos históricos bate exatamente com os buckets de saldo. Zero anomalias detectadas.
            </p>
          </div>
        ) : (
          issues.map((issue, index) => (
            <div key={index} className="flex flex-col p-6 rounded-xl border border-red-500/20 bg-red-500/5 transition-all">
              <div className="flex items-start justify-between">
                <div className="flex gap-4">
                  <div className="p-3 rounded-full flex items-center justify-center bg-red-500/10 text-red-500">
                    <AlertOctagon className="w-5 h-5" />
                  </div>
                  <div>
                    <div className="flex items-center gap-2 mb-1">
                      <h3 className="font-semibold text-lg font-mono">{issue.issueType}</h3>
                      <Badge variant="outline" className={getSeverityColor(issue.severity)}>
                        {issue.severity}
                      </Badge>
                    </div>
                    <p className="text-sm font-mono text-muted-foreground">
                      {issue.description}
                    </p>
                  </div>
                </div>
              </div>
              
              {issue.contextData && (
                <div className="mt-4 pt-4 border-t border-red-500/10">
                  <pre className="text-xs font-mono bg-black/50 p-4 rounded-lg text-red-200 overflow-x-auto">
                    {JSON.stringify(issue.contextData, null, 2)}
                  </pre>
                </div>
              )}
            </div>
          ))
        )}
      </div>
    </div>
  );
}
