"use client";

import { Users, SearchX } from "lucide-react";
import { Button } from "@/components/ui/button";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";

type CustomersEmptyStateProps = {
  variant: "empty" | "no-results";
  onAction?: () => void;
  actionLabel?: string;
};

export function CustomersEmptyState({
  variant,
  onAction,
  actionLabel
}: CustomersEmptyStateProps) {
  const isNoResults = variant === "no-results";

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, ease: [0.25, 0.46, 0.45, 0.94] }}
      className={cn(
        "flex flex-col items-center justify-center rounded-2xl card-premium py-16 px-8",
        "border border-dashed border-border/60"
      )}
    >
      <div
        className={cn(
          "rounded-full p-5 mb-4",
          isNoResults
            ? "bg-muted/50 dark:bg-white/[0.04]"
            : "bg-primary/10 dark:bg-primary/15"
        )}
      >
        {isNoResults ? (
          <SearchX className="h-10 w-10 text-muted-foreground" />
        ) : (
          <Users className="h-10 w-10 text-primary/70" />
        )}
      </div>
      <h3 className="text-lg font-semibold text-foreground mb-1">
        {isNoResults ? "Nenhum resultado encontrado" : "Nenhum cliente cadastrado"}
      </h3>
      <p className="text-[14px] text-muted-foreground text-center max-w-sm mb-6">
        {isNoResults
          ? "Tente ajustar os filtros ou a busca para encontrar o que procura."
          : "Comece cadastrando seu primeiro cliente para gerenciar a base de relacionamento."}
      </p>
      {onAction && actionLabel && (
        <Button onClick={onAction} className="rounded-full px-6">
          {actionLabel}
        </Button>
      )}
    </motion.div>
  );
}
