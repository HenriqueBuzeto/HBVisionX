"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function CheckboxField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          className="h-4 w-4 rounded border-border/80 text-primary focus-visible:ring-ring"
          {...register(name)}
        />
        <span className="text-sm">Marcar</span>
      </label>
    </FieldBase>
  );
}

