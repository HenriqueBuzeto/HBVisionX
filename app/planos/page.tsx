"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";

export default function PlanosPage() {
  const router = useRouter();

  useEffect(() => {
    // Não redirecionar automaticamente para evitar erro de RedirectErrorBoundary
    // router.replace("/upgrade-plano");
  }, [router]);

  return (
    <div className="flex min-h-screen items-center justify-center">
      <div className="text-center">
        <h1 className="text-2xl font-bold mb-4">Planos</h1>
        <a href="/upgrade-plano" className="text-blue-500 hover:text-blue-700 underline">
          Ir para Upgrade de Plano
        </a>
      </div>
    </div>
  );
}
