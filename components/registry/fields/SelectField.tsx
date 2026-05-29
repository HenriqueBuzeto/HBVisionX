"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function SelectField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder,
  options
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  options: Array<{ value: string; label: string }>;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <select
        {...register(name)}
        className="flex h-10 w-full rounded-lg border border-input bg-card px-3 text-sm text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2"
      >
        {placeholder ? (
          <option value="" disabled>
            {placeholder}
          </option>
        ) : null}
        {options.map((o) => (
          <option key={o.value} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
    </FieldBase>
  );
}

