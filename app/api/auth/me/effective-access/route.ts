import { NextResponse } from "next/server";
import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const jar = cookies();
    const names = getAuthCookieNames();
    const accessToken = jar.get(names.accessToken)?.value;

    const requestHeaders = new Headers(request.headers);
    if (accessToken && !requestHeaders.has("authorization")) {
      requestHeaders.set("authorization", `Bearer ${accessToken}`);
    }

    if (!accessToken && !requestHeaders.has("authorization")) {
      return NextResponse.json(
        { code: "UNAUTHORIZED", message: "Sessão não autenticada." },
        { status: 401 }
      );
    }

    // Resolve only the authenticated user's effective access; the admin
    // endpoint requires administrative permissions and is not a session API.
    const { res, payload } = await fetchBackendJson({
      path: "/auth/me/effective-access",
      method: "GET",
      requestHeaders
    });
    return NextResponse.json(payload ?? { code: "EFFECTIVE_ACCESS_ERROR", message: "Não foi possível consultar os acessos." }, {
      status: res.status,
      headers: { "Cache-Control": "private, no-store" }
    });

  } catch (err: any) {
    console.error("[/api/auth/me/effective-access] Internal Exception:", err);
    return NextResponse.json(
      { code: "INTERNAL_SERVER_ERROR", message: err?.message || "Erro interno do servidor." },
      { status: 500 }
    );
  }
}
