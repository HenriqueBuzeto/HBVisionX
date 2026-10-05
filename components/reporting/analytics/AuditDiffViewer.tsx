"use client";

import React, { useMemo } from "react";
import { Check, ArrowRight, Minus } from "lucide-react";
import { Badge } from "@/components/ui/badge";

interface AuditDiffViewerProps {
  beforeJson?: string | null;
  afterJson?: string | null;
}

interface ParsedDiffItem {
  key: string;
  beforeVal: any;
  afterVal: any;
  type: "changed" | "added" | "removed";
}

export function AuditDiffViewer({ beforeJson, afterJson }: AuditDiffViewerProps) {
  const diffs = useMemo<ParsedDiffItem[]>(() => {
    let beforeObj: Record<string, any> = {};
    let afterObj: Record<string, any> = {};

    try {
      if (beforeJson) beforeObj = JSON.parse(beforeJson);
    } catch {
      beforeObj = { raw: beforeJson };
    }

    try {
      if (afterJson) afterObj = JSON.parse(afterJson);
    } catch {
      afterObj = { raw: afterJson };
    }

    const allKeys = Array.from(new Set([...Object.keys(beforeObj), ...Object.keys(afterObj)]));
    const items: ParsedDiffItem[] = [];

    for (const key of allKeys) {
      const b = beforeObj[key];
      const a = afterObj[key];

      if (JSON.stringify(b) !== JSON.stringify(a)) {
        if (b === undefined) {
          items.push({ key, beforeVal: null, afterVal: a, type: "added" });
        } else if (a === undefined) {
          items.push({ key, beforeVal: b, afterVal: null, type: "removed" });
        } else {
          items.push({ key, beforeVal: b, afterVal: a, type: "changed" });
        }
      }
    }

    return items;
  }, [beforeJson, afterJson]);

  if (diffs.length === 0) {
    return (
      <div className="text-xs text-muted-foreground py-2 text-center">
        Sem dados de alteração estruturados registrados para este evento.
      </div>
    );
  }

  const formatValue = (val: any) => {
    if (val === null || val === undefined) return <span className="text-muted-foreground italic text-[11px]">&lt;vazio&gt;</span>;
    if (typeof val === "boolean") return val ? "true" : "false";
    if (typeof val === "object") return JSON.stringify(val);
    return String(val);
  };

  return (
    <div className="space-y-2 text-xs">
      <div className="rounded-lg border border-border/60 overflow-hidden divide-y divide-border/40">
        {diffs.map((d) => (
          <div key={d.key} className="p-2.5 flex items-center justify-between gap-3 hover:bg-muted/30 transition-colors">
            <span className="font-mono font-medium text-foreground text-[11px] truncate max-w-[140px]">{d.key}</span>
            <div className="flex items-center gap-2 text-right">
              {d.type === "added" ? (
                <>
                  <Badge variant="outline" className="text-[10px] text-emerald-600 border-emerald-500/30">Novo</Badge>
                  <span className="font-mono text-emerald-600 font-semibold">{formatValue(d.afterVal)}</span>
                </>
              ) : d.type === "removed" ? (
                <>
                  <Badge variant="outline" className="text-[10px] text-rose-600 border-rose-500/30">Removido</Badge>
                  <span className="font-mono text-rose-600 line-through">{formatValue(d.beforeVal)}</span>
                </>
              ) : (
                <div className="flex items-center gap-1.5 font-mono text-[11px]">
                  <span className="text-muted-foreground line-through">{formatValue(d.beforeVal)}</span>
                  <ArrowRight className="w-3 h-3 text-muted-foreground" />
                  <span className="text-foreground font-bold">{formatValue(d.afterVal)}</span>
                </div>
              )}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
