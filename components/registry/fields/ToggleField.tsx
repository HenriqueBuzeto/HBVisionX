"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function ToggleField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  trueLabel = "Ativo",
  falseLabel = "Inativo"
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  trueLabel?: string;
  falseLabel?: string;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <div className="flex items-center justify-between gap-3 rounded-lg border border-border/60 bg-background/30 px-3 py-2">
        <span className="text-sm text-muted-foreground">{falseLabel}</span>
        <label className="inline-flex items-center gap-3">
          <input
            type="checkbox"
            className="h-5 w-5 rounded border-border/80 text-primary focus-visible:ring-ring"
            {...register(name)}
          />
          <span className="text-sm font-medium">{trueLabel}</span>
        </label>
      </div>
    </FieldBase>
  );
}

