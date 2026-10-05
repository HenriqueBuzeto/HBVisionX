export type LoginPayload = {
  email: string;
  password: string;
  companyCode?: string;
  rememberMe?: boolean;
};


export type LoginResponse = {
  requiresMfa?: boolean;
  mfaToken?: string;
};

export async function login(payload: LoginPayload): Promise<LoginResponse> {
  const res = await fetch("/api/auth/login", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(payload)
  });

  if (!res.ok) {
    const body = await res.json().catch(() => null);
    const msg = body?.error?.message ?? body?.message ?? "Não foi possível autenticar.";
    throw new Error(msg);
  }

  return await res.json().catch(() => ({}));
}

export type MfaVerifyPayload = {
  mfaToken: string;
  totpCode: string;
};

export async function verifyMfa(payload: MfaVerifyPayload): Promise<void> {
  const res = await fetch("/api/auth/mfa-verify", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(payload)
  });

  if (!res.ok) {
    const body = await res.json().catch(() => null);
    const msg = body?.error?.message ?? body?.message ?? "Código MFA inválido.";
    throw new Error(msg);
  }
}

export async function logout(): Promise<void> {
  await fetch("/api/auth/logout", { method: "POST" }).catch(() => null);
}

export async function refreshSession(): Promise<boolean> {
  const res = await fetch("/api/auth/refresh", { method: "POST" });
  return res.ok;
}
