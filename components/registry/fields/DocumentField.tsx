"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { MaskedField } from "./MaskedField";

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

function formatCpf(d: string) {
  return d
    .slice(0, 11)
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d{1,2})$/, "$1-$2");
}

function formatCnpj(d: string) {
  return d
    .slice(0, 14)
    .replace(/^(\d{2})(\d)/, "$1.$2")
    .replace(/^(\d{2})\.(\d{3})(\d)/, "$1.$2.$3")
    .replace(/\.(\d{3})(\d)/, ".$1/$2")
    .replace(/(\d{4})(\d)/, "$1-$2");
}

export function DocumentField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  placeholder,
  documentType = "auto",
  required
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  documentType?: "auto" | "cpf" | "cnpj";
  required?: boolean;
}) {
  const format = (raw: string) => {
    const d = onlyDigits(raw);
    if (documentType === "cpf") return formatCpf(d);
    if (documentType === "cnpj") return formatCnpj(d);
    return d.length <= 11 ? formatCpf(d) : formatCnpj(d);
  };

  return (
    <MaskedField<T>
      name={name}
      label={label}
      control={control}
      errors={errors}
      description={description}
      placeholder={placeholder ?? "000.000.000-00"}
      format={format}
      unformat={(masked) => onlyDigits(masked)}
      required={required}
    />
  );
}

