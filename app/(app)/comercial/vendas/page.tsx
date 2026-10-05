"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";

export default function VendasRedirectPage() {
  const router = useRouter();

  useEffect(() => {
    router.replace("/comercial/vendas/manutencao");
  }, [router]);

  return (
    <div className="flex h-[50vh] items-center justify-center">
      <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-sky-400"></div>
    </div>
  );
}
