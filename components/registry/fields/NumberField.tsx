"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { Input } from "@/components/ui/input";
import { FieldBase } from "./FieldBase";

export function NumberField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder,
  step,
  min,
  max
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  step?: number;
  min?: number;
  max?: number;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Input
        {...register(name, { valueAsNumber: true })}
        type="number"
        placeholder={placeholder}
        step={step}
        min={min}
        max={max}
      />
    </FieldBase>
  );
}

