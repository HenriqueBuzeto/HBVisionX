"use client";

import { useState } from "react";
import { AuthSplitCard } from "@/components/auth/AuthSplitCard";

export default function LoginPage() {
  const [mode, setMode] = useState<"login" | "signup">("login");
  return <AuthSplitCard mode={mode} onModeChange={setMode} />;
}

