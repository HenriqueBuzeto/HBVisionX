"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function FileUploadField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  accept,
  multiple = false,
  onFilesSelected
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  accept?: string;
  multiple?: boolean;
  onFilesSelected?: (files: File[]) => void;
}) {
  const error = (errors as any)?.[name] as any;

  return (
    <FieldBase label={label} description={description} error={error}>
      <Controller
        name={name}
        control={control}
        render={({ field }) => {
          const files: File[] = Array.isArray(field.value)
            ? (field.value as unknown as File[])
            : field.value
              ? [field.value as unknown as File]
              : [];

          return (
            <div className="space-y-3">
              <label className="inline-flex cursor-pointer items-center gap-2 rounded-xl border border-border/60 bg-background/30 px-3 py-2 text-xs font-medium text-foreground hover:bg-muted/40 transition-colors">
                <span>Escolher arquivo(s)</span>
                <input
                  className="hidden"
                  type="file"
                  accept={accept}
                  multiple={multiple}
                  onChange={(e) => {
                    const selected = Array.from(e.target.files ?? []);
                    if (multiple) field.onChange(selected);
                    else field.onChange(selected[0] ?? null);
                    onFilesSelected?.(selected);
                  }}
                />
              </label>

              {files.length ? (
                <ul className="space-y-1 text-xs text-muted-foreground">
                  {files.map((f) => (
                    <li key={`${f.name}-${f.size}`}>{f.name}</li>
                  ))}
                </ul>
              ) : (
                <p className="text-xs text-muted-foreground">Nenhum arquivo selecionado.</p>
              )}
            </div>
          );
        }}
      />
    </FieldBase>
  );
}

