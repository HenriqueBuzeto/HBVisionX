"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { Input } from "@/components/ui/input";
import { FieldBase } from "./FieldBase";

export function SearchSelectField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  placeholder,
  options
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
  options: Array<{ value: string; label: string }>;
}) {
  const error = (errors as any)?.[name] as any;
  const listId = `registry-search-select-${String(name).replace(/\W/g, "-")}`;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Controller
        name={name}
        control={control}
        render={({ field }) => (
          <>
            <Input
              value={String(field.value ?? "")}
              onChange={(e) => field.onChange(e.target.value)}
              placeholder={placeholder ?? "Digite para buscar..."}
              list={listId}
            />
            <datalist id={listId}>
              {options.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.label}
                </option>
              ))}
            </datalist>
          </>
        )}
      />
    </FieldBase>
  );
}

