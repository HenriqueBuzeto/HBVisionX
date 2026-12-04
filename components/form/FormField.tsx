import { ReactNode } from "react";
import { FieldError } from "react-hook-form";
import { cn } from "@/utils/cn";

type FormFieldProps = {
  label: string;
  description?: string;
  error?: FieldError;
  children: ReactNode;
  className?: string;
  required?: boolean;
};

export function FormField({
  label,
  description,
  error,
  children,
  className,
  required
}: FormFieldProps) {
  return (
    <div className={cn("space-y-1", className)}>
      <label className="block text-sm font-medium text-foreground">
        {label}
        {required ? <span className="ml-1 text-destructive font-semibold">*</span> : null}
      </label>
      {description ? (
        <p className="text-xs text-muted-foreground">{description}</p>
      ) : null}
      <div>{children}</div>
      {error ? (
        <p className="text-xs text-red-600">{error.message}</p>
      ) : null}
    </div>
  );
}

