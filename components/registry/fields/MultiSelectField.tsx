"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function MultiSelectField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  options
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  options: Array<{ value: string; label: string }>;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Controller
        name={name}
        control={control}
        render={({ field }) => {
          const value: string[] = Array.isArray(field.value) ? field.value : [];
          return (
            <div className="flex flex-col gap-2">
              {options.map((o) => {
                const checked = value.includes(o.value);
                return (
                  <label key={o.value} className="flex items-center gap-2 text-sm">
                    <input
                      type="checkbox"
                      checked={checked}
                      onChange={(e) => {
                        const next = e.target.checked
                          ? [...value, o.value]
                          : value.filter((v) => v !== o.value);
                        field.onChange(next);
                      }}
                      className="h-4 w-4 rounded border-border/80 text-primary focus-visible:ring-ring"
                    />
                    <span>{o.label}</span>
                  </label>
                );
              })}
            </div>
          );
        }}
      />
    </FieldBase>
  );
}

