"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function RadioGroupField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  options
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  options: Array<{ value: string; label: string }>;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <div className="flex flex-col gap-2">
        {options.map((o) => (
          <label key={o.value} className="inline-flex items-center gap-2 text-sm">
            <input
              type="radio"
              value={o.value}
              {...register(name)}
              className="h-4 w-4 border-border/80 text-primary focus-visible:ring-ring"
            />
            <span>{o.label}</span>
          </label>
        ))}
      </div>
    </FieldBase>
  );
}

