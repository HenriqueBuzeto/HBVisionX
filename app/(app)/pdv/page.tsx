"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";

export default function PdvPremiumPage() {
  const router = useRouter();

  useEffect(() => {
    router.replace("/pdv/balcao");
  }, [router]);

  return null;
}

