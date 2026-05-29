"use client";

import { Button } from "@/components/ui/button";
import { ShieldX } from "lucide-react";
import Link from "next/link";

export default function SemPermissaoPage() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-gray-50 px-4">
      <div className="w-full max-w-md">
        <div className="rounded-2xl border border-red-200 bg-white p-8 shadow-sm">
          <div className="flex flex-col items-center text-center">
            <div className="mb-4 flex h-16 w-16 items-center justify-center rounded-full bg-red-100">
              <ShieldX className="h-8 w-8 text-red-600" />
            </div>

            <h1 className="text-2xl font-semibold text-gray-900">
              Acesso não autorizado
            </h1>

            <p className="mt-2 text-sm text-gray-600">
              Você não tem permissão para acessar esta página.
              Entre em contato com o administrador do sistema caso precise deste acesso.
            </p>

            <div className="mt-6 flex w-full flex-col gap-3">
              <Button asChild className="w-full">
                <Link href="/dashboard">
                  Voltar ao dashboard
                </Link>
              </Button>

              <Button variant="outline" asChild className="w-full">
                <Link href="/access?mode=login">
                  Fazer login novamente
                </Link>
              </Button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
