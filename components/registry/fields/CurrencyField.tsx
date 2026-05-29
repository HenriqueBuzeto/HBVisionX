"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { Input } from "@/components/ui/input";
import { FieldBase } from "./FieldBase";

export function CurrencyField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Input
        {...register(name, { valueAsNumber: true })}
        inputMode="decimal"
        type="number"
        step="0.01"
        placeholder={placeholder}
      />
    </FieldBase>
  );
}

