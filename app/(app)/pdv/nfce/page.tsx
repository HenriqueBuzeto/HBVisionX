"use client";

import { Button } from "@/components/ui/button";
import { Suspense, useEffect } from "react";
import { useSearchParams } from "next/navigation";

function PdvNfcePageInner() {
  const searchParams = useSearchParams();
  const saleId = searchParams?.get("saleId");

  useEffect(() => {
    if (!saleId) {
      window.open("/pdv/balcao", "_self");
      return;
    }
  }, [saleId]);

  if (!saleId) return null;

  return (
    <div className="mx-auto flex max-w-2xl flex-col gap-4 p-6">
      <div className="rounded-2xl border border-border bg-background p-6">
        <h1 className="text-lg font-semibold">NFC-e</h1>
        <p className="mt-2 text-sm text-muted-foreground">
          Esta tela agora é fiscal (pós-venda). Nenhuma finalização é feita aqui.
        </p>
        <p className="mt-3 text-sm">
          <span className="font-semibold">SaleId:</span> {saleId}
        </p>

        <div className="mt-5 flex flex-wrap gap-2">
          <Button onClick={() => window.open("/pdv/balcao", "_self")} type="button">
            Voltar para o PDV
          </Button>
        </div>
      </div>
    </div>
  );
}

export default function PdvNfcePage() {
  return (
    <Suspense fallback={null}>
      <PdvNfcePageInner />
    </Suspense>
  );
}

