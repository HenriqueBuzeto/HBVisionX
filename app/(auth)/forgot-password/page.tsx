"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2, Mail } from "lucide-react";

import { Button } from "@/components/ui/button";
import { AuthBrand } from "@/components/auth/AuthBrand";
import { AuthField } from "@/components/auth/AuthField";
import { AuthInput } from "@/components/auth/AuthInput";

const forgotSchema = z.object({
  email: z.string().min(1, "E-mail é obrigatório").email("Informe um e-mail válido")
});

type ForgotValues = z.infer<typeof forgotSchema>;

export default function ForgotPasswordPage() {
  const router = useRouter();
  const [sent, setSent] = useState(false);

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting }
  } = useForm<ForgotValues>({
    resolver: zodResolver(forgotSchema),
    defaultValues: { email: "" }
  });

  const onSubmit = async (_values: ForgotValues) => {
    setSent(true);
    setTimeout(() => {
      router.push("/login");
    }, 900);
  };

  return (
    <div>
      <div className="space-y-6">
        <div className="flex items-center justify-between">
          <AuthBrand />
          <span className="hidden rounded-full border border-border/60 bg-background/60 px-3 py-1 text-xs font-semibold text-muted-foreground shadow-sm sm:inline-flex">
            Suporte
          </span>
        </div>

        <div>
          <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">Recuperar acesso</h1>
          <p className="mt-2 text-sm leading-relaxed text-muted-foreground">
            Informe seu e-mail para receber instruções de redefinição.
          </p>
        </div>
      </div>

      <div className="mt-8 h-px w-full bg-gradient-to-r from-transparent via-border to-transparent" />

      <form onSubmit={handleSubmit(onSubmit)} className="mt-8 space-y-4">
        <AuthField label="E-mail" error={errors.email as any}>
          <AuthInput
            autoComplete="email"
            type="email"
            placeholder="voce@empresa.com"
            leftIcon={<Mail className="h-4 w-4" />}
            {...register("email")}
          />
        </AuthField>

        <Button
          type="submit"
          size="lg"
          className="mt-2 h-11 w-full shadow-card transition-all duration-150 hover:-translate-y-px hover:shadow-card-hover active:translate-y-0"
          disabled={isSubmitting || sent}
        >
          {sent ? (
            "Enviado"
          ) : isSubmitting ? (
            <span className="inline-flex items-center justify-center gap-2">
              <Loader2 className="h-4 w-4 animate-spin" />
              Enviando...
            </span>
          ) : (
            "Enviar instruções"
          )}
        </Button>

        <p className="pt-1 text-center text-sm text-muted-foreground">
          Voltar para{" "}
          <Link href="/login" className="font-medium text-primary transition-colors hover:text-primary/90 hover:underline underline-offset-4">
            login
          </Link>
        </p>
      </form>
    </div>
  );
}
