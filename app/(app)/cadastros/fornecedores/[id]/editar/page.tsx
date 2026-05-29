"use client";

import { useEffect } from "react";
import { useParams, useRouter } from "next/navigation";

export default function FornecedorEditRedirectPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  useEffect(() => {
    if (!id) return;
    router.replace(`/cadastros/fornecedores/${id}`);
  }, [id, router]);

  return null;
}
