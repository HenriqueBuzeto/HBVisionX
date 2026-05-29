import { ReactNode } from "react";
import { FieldError } from "react-hook-form";
import { cn } from "@/utils/cn";

type AuthFieldProps = {
  label: string;
  description?: string;
  error?: FieldError;
  children: ReactNode;
  className?: string;
  compact?: boolean;
  reserveErrorSpace?: boolean;
};

export function AuthField({
  label,
  description,
  error,
  children,
  className,
  compact = false,
  reserveErrorSpace = true
}: AuthFieldProps) {
  return (
    <div className={cn(compact ? "space-y-1" : "space-y-1.5", className)}>
      <div className={cn("flex items-baseline justify-between gap-3", compact ? "min-h-4" : "")}> 
        <label
          className={cn(
            "font-semibold tracking-wide text-foreground/80",
            compact ? "text-[11px]" : "text-xs"
          )}
        >
          {label}
        </label>
        {description ? (
          <span className={cn("text-muted-foreground", compact ? "text-[11px]" : "text-xs")}>
            {description}
          </span>
        ) : null}
      </div>
      <div>{children}</div>
      {error ? (
        <p className="text-xs font-medium text-rose-600">{error.message}</p>
      ) : reserveErrorSpace ? (
        <div className={cn(compact ? "h-2" : "h-4")} />
      ) : null}
    </div>
  );
}
