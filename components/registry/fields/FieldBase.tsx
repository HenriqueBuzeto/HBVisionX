"use client";

import type { ReactNode } from "react";
import type { FieldError } from "react-hook-form";
import { FormField } from "@/components/form/FormField";

export function FieldBase({
  label,
  description,
  error,
  children
}: {
  label: string;
  description?: string;
  error?: FieldError;
  children: ReactNode;
}) {
  return (
    <FormField label={label} description={description} error={error}>
      {children}
    </FormField>
  );
}

