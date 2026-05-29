import { cn } from "@/utils/cn";

type StatusBadgeProps = {
  label: string;
  variant?: "default" | "success" | "warning" | "error";
};

export function StatusBadge({
  label,
  variant = "default"
}: StatusBadgeProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-[12px] font-semibold tracking-[-0.01em] border shadow-[0_1px_2px_rgba(15,23,42,0.04)]",
        variant === "default" &&
          "bg-muted/55 text-muted-foreground border-black/[0.06] dark:border-white/[0.08]",
        variant === "success" &&
          "bg-emerald-500/10 text-emerald-700 border-emerald-500/18 dark:text-emerald-300 dark:border-emerald-400/18 shadow-[0_1px_2px_rgba(16,185,129,0.06)]",
        variant === "warning" &&
          "bg-orange-500/10 text-orange-700 border-orange-500/18 dark:text-orange-300 dark:border-orange-400/18 shadow-[0_1px_2px_rgba(249,115,22,0.08)]",
        variant === "error" &&
          "bg-rose-500/10 text-rose-700 border-rose-500/18 dark:text-rose-300 dark:border-rose-400/18 shadow-[0_1px_2px_rgba(244,63,94,0.08)]"
      )}
    >
      {label}
    </span>
  );
}

