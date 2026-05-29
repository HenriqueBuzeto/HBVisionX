"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { TextField } from "./TextField";

export function DateField<T extends FieldValues>({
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
  return (
    <TextField<T>
      name={name}
      label={label}
      register={register}
      errors={errors}
      description={description}
      placeholder={placeholder}
      type="date"
      autoComplete="off"
    />
  );
}

