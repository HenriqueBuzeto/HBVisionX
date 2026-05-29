"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import type { InputHTMLAttributes } from "react";
import { Input } from "@/components/ui/input";
import { FieldBase } from "./FieldBase";

export function TextField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder,
  type = "text",
  autoComplete,
  ...inputProps
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  type?: InputHTMLAttributes<HTMLInputElement>["type"];
  autoComplete?: string;
} & Omit<InputHTMLAttributes<HTMLInputElement>, "name" | "type" | "defaultValue">) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Input
        {...register(name)}
        type={type}
        placeholder={placeholder}
        autoComplete={autoComplete}
        {...inputProps}
      />
    </FieldBase>
  );
}

