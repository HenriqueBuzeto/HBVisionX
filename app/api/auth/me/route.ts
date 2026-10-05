import { NextResponse } from "next/server";
import { cookies } from "next/headers";
import { getAccessTokenFromCookies } from "@/app/api/_proxy/backendAuth";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const jar = cookies();
    const names = getAuthCookieNames();
    const refreshToken = jar.get(names.refreshToken)?.value;

    const requestHeaders = new Headers(request.headers);
    const token = getAccessTokenFromCookies(requestHeaders);

    if (token && !requestHeaders.has("authorization")) {
      requestHeaders.set("authorization", `Bearer ${token}`);
    }

    // Se não há accessToken, nem header authorization e nem refreshToken, é 401 direto sem chamar o backend
    if (!token && !requestHeaders.has("authorization") && !refreshToken) {
      return NextResponse.json(
        { code: "UNAUTHORIZED", message: "Sessão não autenticada." },
        { status: 401 }
      );
    }

    const { res, payload } = await fetchBackendJson({
      path: "/auth/me",
      method: "GET",
      requestHeaders
    });

    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      return NextResponse.json(
        { code: "GATEWAY_TIMEOUT", message: "Serviço de backend indisponível (502 Bad Gateway)." },
        { status: 502 }
      );
    }

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro na autenticação" }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (err: any) {
    console.error("[/api/auth/me] Exception:", err);
    return NextResponse.json(
      { code: "GATEWAY_ERROR", message: err?.message ?? "Falha na comunicação com o backend." },
      { status: 502 }
    );
  }
}
