import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request) {
  try {
    const body = await request.json();

    const { res, payload } = await fetchBackendJson({
      path: "/auth/validate-coupon",
      method: "POST",
      requestHeaders: request.headers,
      body
    });

    if (!res.ok) {
      return NextResponse.json(
        payload ?? { valid: false, message: "Cupom inválido ou expirado." },
        { status: res.status }
      );
    }

    return NextResponse.json(payload);
  } catch (err: any) {
    return NextResponse.json(
      { valid: false, message: err?.message || "Erro ao validar cupom." },
      { status: 500 }
    );
  }
}
