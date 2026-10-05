"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2, Mail, ArrowLeft } from "lucide-react";

import { Button } from "@/components/ui/button";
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
    }, 2000);
  };

  return (
    <div className="flex min-h-screen flex-col items-center justify-center p-6 bg-zinc-50 dark:bg-zinc-950">
      {/* Background decoration elements */}
      <div className="pointer-events-none absolute inset-0 overflow-hidden z-0">
        <div className="absolute -left-20 -top-20 h-96 w-96 rounded-full bg-orange-500/5 blur-[120px]" />
        <div className="absolute -right-20 -bottom-20 h-96 w-96 rounded-full bg-violet-500/5 blur-[120px]" />
        {/* Fine grid */}
        <div className="absolute inset-0 bg-[linear-gradient(to_right,rgba(0,0,0,0.015)_1px,transparent_1px),linear-gradient(to_bottom,rgba(0,0,0,0.015)_1px,transparent_1px)] dark:bg-[linear-gradient(to_right,rgba(255,255,255,0.008)_1px,transparent_1px),linear-gradient(to_bottom,rgba(255,255,255,0.008)_1px,transparent_1px)] bg-[size:32px_32px]" />
      </div>

      <div className="relative z-10 w-full max-w-[440px] rounded-2xl border border-zinc-200/80 bg-white p-8 shadow-[0_12px_40px_rgba(15,23,42,0.04)] dark:border-zinc-800/80 dark:bg-zinc-900/40 backdrop-blur-md">
        
        {/* Header Logo */}
        <div className="flex items-center gap-2 mb-6">
          <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-br from-orange-500 to-amber-600 shadow-[0_4px_12px_rgba(249,115,22,0.25)]">
            <span className="text-base font-bold text-white">HB</span>
          </div>
          <span className="text-base font-bold tracking-tight text-foreground bg-gradient-to-r from-zinc-900 to-zinc-600 dark:from-white dark:to-zinc-400 bg-clip-text text-transparent">
            HBVisionX
          </span>
        </div>

        <div className="space-y-2">
          <h1 className="text-xl font-bold tracking-tight text-foreground sm:text-2xl">Recuperar acesso</h1>
          <p className="text-xs leading-relaxed text-muted-foreground">
            Informe seu e-mail cadastrado para receber instruções de redefinição da sua senha.
          </p>
        </div>

        <div className="my-6 h-px w-full bg-gradient-to-r from-transparent via-zinc-200/60 dark:via-zinc-800/60 to-transparent" />

        {sent ? (
          <div className="rounded-xl bg-emerald-50 dark:bg-emerald-950/20 border border-emerald-200/50 dark:border-emerald-800/30 p-4 text-center">
            <p className="text-sm font-semibold text-emerald-800 dark:text-emerald-400">Instruções enviadas!</p>
            <p className="text-xs text-emerald-600 dark:text-emerald-500/80 mt-1">Verifique sua caixa de entrada nos próximos minutos.</p>
          </div>
        ) : (
          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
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
              className="mt-2 h-11 w-full bg-primary text-primary-foreground hover:bg-primary/95 shadow-md shadow-orange-500/10 transition-all duration-150 active:scale-[0.99] rounded-xl font-medium"
              disabled={isSubmitting}
            >
              {isSubmitting ? (
                <span className="inline-flex items-center justify-center gap-2">
                  <Loader2 className="h-4 w-4 animate-spin" />
                  Enviando...
                </span>
              ) : (
                "Enviar instruções"
              )}
            </Button>
          </form>
        )}

        <div className="mt-6 flex justify-center">
          <Link 
            href="/login" 
            className="inline-flex items-center gap-2 text-xs font-semibold text-muted-foreground hover:text-foreground transition-colors"
          >
            <ArrowLeft className="h-3 w-3" />
            Voltar para o login
          </Link>
        </div>

      </div>
    </div>
  );
}
