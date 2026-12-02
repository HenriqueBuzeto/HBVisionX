"use client";

import { useEffect, useState } from "react";
import { AuthSplitCard } from "@/components/auth/AuthSplitCard";

export default function LoginPage() {
  const [mode, setMode] = useState<"login" | "signup">("login");
  useEffect(() => {
    if (new URLSearchParams(window.location.search).get("mode") === "signup") setMode("signup");
  }, []);
  return <AuthSplitCard mode={mode} onModeChange={setMode} />;
}

