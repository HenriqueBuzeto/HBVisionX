import { NextResponse } from "next/server";
import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET() {
  try {
    const jar = cookies();
    const names = getAuthCookieNames();
    const accessToken = jar.get(names.accessToken)?.value;

    if (!accessToken) {
      return NextResponse.json(
        { success: false, error: { code: "token_invalid_or_expired", message: "Sessão ausente." } },
        { status: 401 }
      );
    }

    const { res, payload } = await fetchBackendJson({
      path: "/auth/me",
      method: "GET",
      requestHeaders: new Headers({ authorization: `Bearer ${accessToken}` })
    });

    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      throw new Error("fetch failed");
    }

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
