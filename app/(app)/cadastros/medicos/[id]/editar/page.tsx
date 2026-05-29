"use client";

import { useEffect } from "react";
import { useParams, useRouter } from "next/navigation";

export default function MedicosEditRedirectPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  useEffect(() => {
    if (!id) return;
    router.replace(`/cadastros/medicos/${id}`);
  }, [id, router]);

  return null;
}
