"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { Input } from "@/components/ui/input";
import { FieldBase } from "./FieldBase";

export function MaskedField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  placeholder,
  format,
  unformat,
  required
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  format: (raw: string) => string;
  unformat?: (masked: string) => string;
  required?: boolean;
}) {
  return (
    <FieldBase label={label} description={description} errors={errors} name={name} required={required}>
      <Controller
        name={name}
        control={control}
        render={({ field }) => (
          <Input
            value={format(String(field.value ?? ""))}
            onChange={(e) => {
              const masked = e.target.value;
              const nextRaw = unformat ? unformat(masked) : masked;
              field.onChange(nextRaw);
            }}
            placeholder={placeholder}
          />
        )}
      />
    </FieldBase>
  );
}

