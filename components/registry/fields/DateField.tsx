"use client";

import type { FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { TextField } from "./TextField";

function calculateAge(birthDateString?: string): number | null {
  if (!birthDateString) return null;
  const birth = new Date(birthDateString);
  if (Number.isNaN(birth.getTime())) return null;
  const today = new Date();
  let age = today.getFullYear() - birth.getFullYear();
  const m = today.getMonth() - birth.getMonth();
  if (m < 0 || (m === 0 && today.getDate() < birth.getDate())) {
    age--;
  }
  return age >= 0 && age <= 130 ? age : null;
}

export function DateField<T extends FieldValues>({
  name,
  label,
  register,
  errors,
  description,
  placeholder,
  value,
  showAge = false,
  required
}: {
  name: Path<T>;
  label: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  value?: string;
  showAge?: boolean;
  required?: boolean;
}) {
  const age = showAge && value ? calculateAge(value) : null;
  const displayLabel = age != null ? `${label} (${age} ${age === 1 ? "ano" : "anos"})` : label;

  return (
    <div className="relative">
      <TextField<T>
        name={name}
        label={displayLabel}
        register={register}
        errors={errors}
        description={description}
        placeholder={placeholder}
        type="date"
        autoComplete="off"
        required={required}
      />
      {age != null ? (
        <span className="pointer-events-none absolute right-9 top-[35px] hidden sm:inline-flex items-center rounded-full bg-primary/10 px-2 py-0.5 text-xs font-semibold text-primary">
          {age} {age === 1 ? "ano" : "anos"}
        </span>
      ) : null}
    </div>
  );
}

