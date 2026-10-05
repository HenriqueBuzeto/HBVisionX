"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";

export default function PreVendasRedirectPage() {
  const router = useRouter();

  useEffect(() => {
    router.replace("/pdv/balcao");
  }, [router]);

  return (
    <div className="flex h-[50vh] flex-col items-center justify-center gap-3">
      <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-sky-400"></div>
      <p className="text-sm text-muted-foreground">Redirecionando para o Balcão Comercial...</p>
    </div>
  );
}
