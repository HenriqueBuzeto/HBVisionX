"use client";

import type { Control, FieldErrors, FieldValues, Path, UseFormRegister } from "react-hook-form";
import { EmailField } from "./EmailField";
import { PhoneField } from "./PhoneField";
import { TextField } from "./TextField";

export function ContactBlock<T extends FieldValues>({
  prefix,
  register,
  control,
  errors,
  title = "Contato"
}: {
  prefix: string;
  register: UseFormRegister<T>;
  control: Control<T>;
  errors?: FieldErrors<T>;
  title?: string;
}) {
  const contactName = `${prefix}.name` as Path<T>;
  const phone = `${prefix}.phone` as Path<T>;
  const email = `${prefix}.email` as Path<T>;

  return (
    <div className="space-y-4">
      <h3 className="text-sm font-semibold text-foreground">{title}</h3>
      <div className="grid gap-4 md:grid-cols-2">
        <TextField<T>
          name={contactName}
          label="Nome"
          register={register}
          errors={errors}
          placeholder="Contato / Responsável"
        />
        <PhoneField<T>
          name={phone}
          label="Telefone"
          control={control}
          errors={errors}
          placeholder="(11) 99999-9999"
          required={true}
        />
        <EmailField<T>
          name={email}
          label="E-mail"
          register={register}
          errors={errors}
          placeholder="contato@empresa.com"
        />
      </div>
    </div>
  );
}

