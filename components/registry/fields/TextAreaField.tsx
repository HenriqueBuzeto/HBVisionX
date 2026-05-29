"use client";

import type {
  FieldErrors,
  FieldValues,
  Path,
  UseFormRegister
} from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function TextAreaField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder,
  rows = 5
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  rows?: number;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <textarea
        {...register(name)}
        placeholder={placeholder}
        rows={rows}
        className="w-full resize-none rounded-lg border border-border/60 bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
      />
    </FieldBase>
  );
}

