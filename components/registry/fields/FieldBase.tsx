"use client";

import type { ReactNode } from "react";
import type { FieldError } from "react-hook-form";
import { FormField } from "@/components/form/FormField";

function getNestedError(errors: any, path: string): FieldError | undefined {
  if (!errors || !path) return undefined;
  if (errors[path]) return errors[path];
  const parts = path.split(".");
  let cur = errors;
  for (const part of parts) {
    if (!cur || typeof cur !== "object") return undefined;
    cur = cur[part];
  }
  return cur;
}

export function FieldBase({
  label,
  description,
  error,
  errors,
  name,
  required,
  children
}: {
  label: string;
  description?: string;
  error?: FieldError;
  errors?: any;
  name?: string;
  required?: boolean;
  children: ReactNode;
}) {
  const resolvedError = error ?? (errors && name ? getNestedError(errors, name) : undefined);

  return (
    <FormField label={label} description={description} error={resolvedError} required={required}>
      {children}
    </FormField>
  );
}

