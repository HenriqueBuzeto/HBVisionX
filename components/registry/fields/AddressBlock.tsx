"use client";

import type { Control, FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { TextField } from "./TextField";

export function AddressBlock<T extends FieldValues>({
  prefix,
  register,
  errors,
  title = "Endereço"
}: {
  prefix: string;
  register: UseFormRegister<T>;
  errors?: FieldErrors<T>;
  title?: string;
}) {
  const cep = `${prefix}.cep` as Path<T>;
  const street = `${prefix}.street` as Path<T>;
  const number = `${prefix}.number` as Path<T>;
  const complement = `${prefix}.complement` as Path<T>;
  const neighborhood = `${prefix}.neighborhood` as Path<T>;
  const city = `${prefix}.city` as Path<T>;
  const state = `${prefix}.state` as Path<T>;

  return (
    <div className="space-y-4">
      <h3 className="text-sm font-semibold text-foreground">{title}</h3>
      <div className="grid gap-4 md:grid-cols-2">
        <TextField<T> name={cep} label="CEP" register={register} errors={errors} placeholder="00000-000" />
        <TextField<T> name={street} label="Logradouro" register={register} errors={errors} placeholder="Rua / Avenida" />
        <TextField<T> name={number} label="Número" register={register} errors={errors} placeholder="S/N" />
        <TextField<T> name={complement} label="Complemento" register={register} errors={errors} placeholder="Apto, Bloco, etc." />
        <TextField<T> name={neighborhood} label="Bairro" register={register} errors={errors} placeholder="Bairro" />
        <TextField<T> name={city} label="Cidade" register={register} errors={errors} placeholder="Cidade" />
        <TextField<T> name={state} label="UF" register={register} errors={errors} placeholder="UF" />
      </div>
    </div>
  );
}

