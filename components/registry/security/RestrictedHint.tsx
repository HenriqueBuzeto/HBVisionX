"use client";

import { Lock } from "lucide-react";

export function RestrictedHint({ message }: { message: string }) {
  return (
    <div
      className="mt-1 inline-flex items-center gap-1 text-[11px] text-muted-foreground"
      title={message}
      aria-label={message}
    >
      <Lock className="h-3 w-3" />
      <span>Sem permissão para editar</span>
    </div>
  );
}

