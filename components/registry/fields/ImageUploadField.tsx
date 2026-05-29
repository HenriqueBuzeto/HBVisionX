"use client";

import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { FieldBase } from "./FieldBase";

export function ImageUploadField<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  onFilesSelected,
  multiple = false
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  onFilesSelected?: (files: File[]) => void;
  multiple?: boolean;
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
                <span>Escolher imagem(ns)</span>
                <input
                  className="hidden"
                  type="file"
                  accept="image/*"
                  multiple={multiple}
                  onChange={(e) => {
                    const selected = Array.from(e.target.files ?? []);
                    const next = multiple ? selected : selected[0] ? [selected[0]] : [];
                    field.onChange(multiple ? selected : next[0] ?? null);
                    onFilesSelected?.(selected);
                  }}
                />
              </label>

              {files.length === 0 ? (
                <p className="text-xs text-muted-foreground">Nenhuma imagem selecionada.</p>
              ) : (
                <div className="flex flex-wrap gap-3">
                  {files.slice(0, 8).map((f, idx) => {
                    const url = URL.createObjectURL(f);
                    return (
                      <div
                        key={`${f.name}-${f.size}-${idx}`}
                        className="relative h-20 w-20 overflow-hidden rounded-lg border border-border/60 bg-background/30"
                      >
                        {/* eslint-disable-next-line @next/next/no-img-element */}
                        <img src={url} alt={f.name} className="h-full w-full object-cover" />
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          );
        }}
      />
    </FieldBase>
  );
}

