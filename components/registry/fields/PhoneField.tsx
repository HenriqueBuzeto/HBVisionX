"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { MaskedField } from "./MaskedField";

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

function formatPhone(raw: string) {
  const d = onlyDigits(raw);
  if (!d) return "";

  if (d.length <= 2) return `(${d}`;
  if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
  if (d.length <= 10)
    return `(${d.slice(0, 2)}) ${d.slice(2, 6)}-${d.slice(6)}`;

  // 11+ digits: (DD) 9XXXX-XXXX
  return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7, 11)}`;
}

export function PhoneField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  placeholder,
  required
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  required?: boolean;
}) {
  return (
    <MaskedField<T>
      name={name}
      label={label}
      control={control}
      errors={errors}
      description={description}
      placeholder={placeholder ?? "(11) 99999-9999"}
      format={formatPhone}
      unformat={(masked) => onlyDigits(masked)}
      required={required}
    />
  );
}

