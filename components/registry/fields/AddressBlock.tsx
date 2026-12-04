"use client";

import { useState } from "react";
import type { FieldErrors, FieldValues, Path, UseFormRegister, UseFormSetValue } from "react-hook-form";
import { TextField } from "./TextField";
import { SelectField } from "./SelectField";
import { toast } from "sonner";
import { Loader2 } from "lucide-react";

export const ESTADOS_BRASIL = [
  { value: "AC", label: "AC - Acre" },
  { value: "AL", label: "AL - Alagoas" },
  { value: "AP", label: "AP - Amapá" },
  { value: "AM", label: "AM - Amazonas" },
  { value: "BA", label: "BA - Bahia" },
  { value: "CE", label: "CE - Ceará" },
  { value: "DF", label: "DF - Distrito Federal" },
  { value: "ES", label: "ES - Espírito Santo" },
  { value: "GO", label: "GO - Goiás" },
  { value: "MA", label: "MA - Maranhão" },
  { value: "MT", label: "MT - Mato Grosso" },
  { value: "MS", label: "MS - Mato Grosso do Sul" },
  { value: "MG", label: "MG - Minas Gerais" },
  { value: "PA", label: "PA - Pará" },
  { value: "PB", label: "PB - Paraíba" },
  { value: "PR", label: "PR - Paraná" },
  { value: "PE", label: "PE - Pernambuco" },
  { value: "PI", label: "PI - Piauí" },
  { value: "RJ", label: "RJ - Rio de Janeiro" },
  { value: "RN", label: "RN - Rio Grande do Norte" },
  { value: "RS", label: "RS - Rio Grande do Sul" },
  { value: "RO", label: "RO - Rondônia" },
  { value: "RR", label: "RR - Roraima" },
  { value: "SC", label: "SC - Santa Catarina" },
  { value: "SP", label: "SP - São Paulo" },
  { value: "SE", label: "SE - Sergipe" },
  { value: "TO", label: "TO - Tocantins" }
];

export function AddressBlock<T extends FieldValues>({
  prefix,
  register,
  setValue,
  errors,
  title = "Endereço"
}: {
  prefix: string;
  register: UseFormRegister<T>;
  setValue?: UseFormSetValue<T>;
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

  const [loadingCep, setLoadingCep] = useState(false);

  const fetchCep = async (rawCep: string) => {
    const clean = rawCep.replace(/\D/g, "");
    if (!clean) return;
    if (clean.length !== 8) {
      toast.error("CEP inválido", {
        description: "O CEP deve conter 8 dígitos numéricos."
      });
      return;
    }

    if (!setValue) return;

    setLoadingCep(true);
    try {
      const res = await fetch(`https://viacep.com.br/ws/${clean}/json/`);
      if (!res.ok) throw new Error("Erro na consulta");
      const data = await res.json();
      if (data.erro) {
        toast.error("CEP não encontrado", {
          description: "Verifique o CEP informado e tente novamente."
        });
        return;
      }

      setValue(street, (data.logradouro || "") as any, { shouldValidate: true, shouldDirty: true });
      setValue(neighborhood, (data.bairro || "") as any, { shouldValidate: true, shouldDirty: true });
      setValue(city, (data.localidade || "") as any, { shouldValidate: true, shouldDirty: true });
      setValue(state, (data.uf || "") as any, { shouldValidate: true, shouldDirty: true });

      toast.success("Endereço preenchido!", {
        description: `${data.logradouro ? data.logradouro + ", " : ""}${data.localidade} - ${data.uf}`
      });
    } catch {
      toast.error("Erro ao consultar CEP", {
        description: "Não foi possível buscar o endereço automaticamente. Preencha manualmente."
      });
    } finally {
      setLoadingCep(false);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <h3 className="text-sm font-semibold text-foreground">{title}</h3>
        {loadingCep ? (
          <span className="flex items-center gap-1.5 text-xs text-primary font-medium">
            <Loader2 className="h-3.5 w-3.5 animate-spin" /> Buscando CEP...
          </span>
        ) : null}
      </div>
      <div className="grid gap-4 md:grid-cols-2">
        <TextField<T>
          name={cep}
          label="CEP"
          register={register}
          errors={errors}
          placeholder="00000-000"
          onBlur={(e) => fetchCep(e.target.value)}
        />
        <TextField<T> name={street} label="Logradouro" register={register} errors={errors} placeholder="Rua / Avenida" />
        <TextField<T> name={number} label="Número" register={register} errors={errors} placeholder="S/N" />
        <TextField<T> name={complement} label="Complemento" register={register} errors={errors} placeholder="Apto, Bloco, etc." />
        <TextField<T> name={neighborhood} label="Bairro" register={register} errors={errors} placeholder="Bairro" />
        <TextField<T> name={city} label="Cidade" register={register} errors={errors} placeholder="Cidade" />
        <SelectField<T>
          name={state}
          label="UF"
          register={register}
          errors={errors}
          placeholder="Selecione o Estado (UF)"
          options={ESTADOS_BRASIL}
        />
      </div>
    </div>
  );
}

