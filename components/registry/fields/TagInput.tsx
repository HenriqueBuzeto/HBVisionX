"use client";

import { useMemo, useState } from "react";
import type { Control, FieldErrors, FieldValues, Path } from "react-hook-form";
import { Controller } from "react-hook-form";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { FieldBase } from "./FieldBase";

export function TagInput<T extends FieldValues>({
  name,
  label,
  control,
  errors,
  description,
  placeholder = "Adicionar tag"
}: {
  name: Path<T>;
  label: string;
  control: Control<T>;
  errors?: FieldErrors<T>;
  description?: string;
  placeholder?: string;
}) {
  const [draft, setDraft] = useState("");
  const error = (errors as any)?.[name] as any;

  const canAdd = useMemo(() => draft.trim().length > 0, [draft]);

  return (
    <FieldBase label={label} description={description} error={error}>
      <Controller
        name={name}
        control={control}
        render={({ field }) => {
          const value: string[] = Array.isArray(field.value) ? field.value : [];

          return (
            <div className="space-y-3">
              <div className="flex gap-2">
                <Input
                  value={draft}
                  onChange={(e) => setDraft(e.target.value)}
                  placeholder={placeholder}
                  onKeyDown={(e) => {
                    if (e.key !== "Enter") return;
                    e.preventDefault();
                    if (!canAdd) return;
                    const next = [...value, draft.trim()];
                    field.onChange(next);
                    setDraft("");
                  }}
                />
                <Button
                  type="button"
                  onClick={() => {
                    if (!canAdd) return;
                    const next = [...value, draft.trim()];
                    field.onChange(next);
                    setDraft("");
                  }}
                >
                  Adicionar
                </Button>
              </div>

              {value.length === 0 ? (
                <p className="text-xs text-muted-foreground">Nenhuma tag adicionada.</p>
              ) : (
                <div className="flex flex-wrap gap-2">
                  {value.map((t) => (
                    <span
                      key={t}
                      className="inline-flex items-center gap-2 rounded-full border border-border/80 bg-background px-3 py-1 text-xs"
                    >
                      {t}
                      <button
                        type="button"
                        aria-label={`Remover tag ${t}`}
                        className="text-muted-foreground hover:text-foreground"
                        onClick={() => field.onChange(value.filter((x) => x !== t))}
                      >
                        ×
                      </button>
                    </span>
                  ))}
                </div>
              )}
            </div>
          );
        }}
      />
    </FieldBase>
  );
}

