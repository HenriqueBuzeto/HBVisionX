"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";

export default function AdminSaasRootPage() {
  const router = useRouter();

  useEffect(() => {
    // Redireciona automaticamente para a página de login do admin
    router.replace("/adminhbvisionx/login");
  }, [router]);

  return (
    <div className="min-h-screen bg-slate-950 flex items-center justify-center">
      <div className="h-8 w-8 border-4 border-cyan-500 border-t-transparent rounded-full animate-spin"></div>
    </div>
  );
}
