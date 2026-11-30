import { NextResponse } from "next/server";
import {
  generateCsrfToken,
  setAuthCookies,
  setCsrfCookie
} from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

type SignupRequest = {
  tenantName: string;
  name: string;
  email: string;
  password: string;
  phone?: string;
  cnpj: string;
};

export async function POST(request: Request) {
  try {
    const body = (await request.json()) as SignupRequest;

    const { res, payload } = await fetchBackendJson({
      path: "/auth/signup",
      method: "POST",
      requestHeaders: request.headers,
      body: {
        tenantName: body.tenantName,
        name: body.name,
        email: body.email,
        password: body.password,
        phone: body.phone ?? null,
        cnpj: body.cnpj
      }
    });

    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      throw new Error("fetch failed");
    }

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao criar conta" }, { status: res.status });
    }

    const data = payload?.data ?? payload;

    const accessToken = String(data?.accessToken ?? "");
    const refreshToken = String(data?.refreshToken ?? "");
    const accessExp = Number(data?.accessTokenExpiresInSeconds ?? 900);
    const refreshExp = Number(data?.refreshTokenExpiresInSeconds ?? 1209600);

    if (!accessToken || !refreshToken) {
      return NextResponse.json({ message: "Resposta inválida do servidor de autenticação." }, { status: 502 });
    }

    await setAuthCookies({
      accessToken,
      refreshToken,
      accessMaxAgeSeconds: accessExp,
      refreshMaxAgeSeconds: refreshExp
    });

    const csrf = generateCsrfToken();
    await setCsrfCookie(csrf, refreshExp);

    return NextResponse.json(
      {
        success: true,
        data: {
          user: data?.user ?? null
        }
      },
      { status: 200 }
    );
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
