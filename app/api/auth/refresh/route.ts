import { NextResponse } from "next/server";
import {
  generateCsrfToken,
  getAuthCookieNames,
  setAuthCookies,
  setCsrfCookie
} from "@/lib/auth/sessionCookies";
import { cookies } from "next/headers";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST() {
  try {
    const jar = await cookies();
    const names = getAuthCookieNames();
    const refreshToken = jar.get(names.refreshToken)?.value;

    if (!refreshToken) {
      return NextResponse.json(
        { success: false, error: { code: "refresh_token_missing", message: "Sessão ausente." } },
        { status: 401 }
      );
    }

    const { res, payload } = await fetchBackendJson({
      path: "/auth/refresh",
      method: "POST",
      requestHeaders: undefined,
      body: { refreshToken }
    });

    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      throw new Error("fetch failed");
    }

    if (!res.ok) {
      if (res.status === 401) {
        const { clearAuthCookies } = await import("@/lib/auth/sessionCookies");
        await clearAuthCookies();
      }
      return NextResponse.json(payload ?? { message: "Erro ao atualizar sessão" }, { status: res.status });
    }

    const data = payload?.data ?? payload;

    const accessToken = String(data?.accessToken ?? "");
    const nextRefreshToken = String(data?.refreshToken ?? "");
    const accessExp = Number(data?.accessTokenExpiresInSeconds ?? 900);
    const refreshExp = Number(data?.refreshTokenExpiresInSeconds ?? 1209600);

    if (!accessToken || !nextRefreshToken) {
      return NextResponse.json({ message: "Resposta inválida do servidor de autenticação." }, { status: 502 });
    }

    await setAuthCookies({
      accessToken,
      refreshToken: nextRefreshToken,
      accessMaxAgeSeconds: accessExp,
      refreshMaxAgeSeconds: refreshExp
    });

    const csrf = generateCsrfToken();
    await setCsrfCookie(csrf, refreshExp);

    return NextResponse.json({ success: true, data: null }, { status: 200 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
