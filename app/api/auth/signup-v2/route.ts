import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import {
  generateCsrfToken,
  setAuthCookies,
  setCsrfCookie
} from "@/lib/auth/sessionCookies";

export const runtime = "nodejs";

type SignupV2Request = {
  tradeName: string;
  legalName: string;
  cnpj: string;
  stateRegistration?: string | null;
  phone?: string | null;
  segment?: string;
  branchCount?: number;
  domainSlug: string;

  firstName: string;
  lastName: string;
  cpf?: string | null;
  secondaryEmail: string;
  whatsapp?: string | null;
  jobTitle?: string | null;

  password: string;
  planCode: string;
  acceptTerms: boolean;
  couponCode?: string | null;
  billingDay?: number | null;
};

export async function POST(request: Request) {
  try {
    const body = (await request.json()) as SignupV2Request;

    const { res, payload } = await fetchBackendJson({
      path: "/auth/signup-v2",
      method: "POST",
      requestHeaders: request.headers,
      body
    });

    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      throw new Error("fetch failed");
    }

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao criar conta" }, { status: res.status });
    }

    const data = payload?.data ?? payload;
    const auth = data?.auth ?? data?.Auth ?? data;

    const accessToken = String(auth?.accessToken ?? "");
    const refreshToken = String(auth?.refreshToken ?? "");
    const accessExp = Number(auth?.accessTokenExpiresInSeconds ?? 900);
    const refreshExp = Number(auth?.refreshTokenExpiresInSeconds ?? 1209600);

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
          user: auth?.user ?? null,
          internalEmail: String(data?.internalEmail ?? ""),
          internalEmailDomain: String(data?.internalEmailDomain ?? ""),
          domainSlug: String(data?.domainSlug ?? ""),
          planCode: String(data?.planCode ?? "")
        }
      },
      { status: 200 }
    );
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
