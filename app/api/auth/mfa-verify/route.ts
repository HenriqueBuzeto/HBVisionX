import { NextResponse } from "next/server";
import {
  generateCsrfToken,
  setAuthCookies,
  setCsrfCookie,
  setPermissionsCookie
} from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

type MfaVerifyRequest = {
  mfaToken: string;
  totpCode: string;
};

export async function POST(request: Request) {
  try {
    const body = (await request.json()) as MfaVerifyRequest;

    const { res, payload } = await fetchBackendJson({
      path: "/auth/mfa/verify",
      method: "POST",
      requestHeaders: request.headers,
      body: {
        mfaToken: body.mfaToken,
        totpCode: body.totpCode
      }
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Código MFA inválido" }, { status: res.status });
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

    // Buscar permissões do usuário e salvar em cookie
    try {
      const permsRes = await fetchBackendJson({
        path: "/auth/permissions/my",
        method: "GET",
        requestHeaders: new Headers({ Authorization: `Bearer ${accessToken}` })
      });

      if (permsRes.res.ok && permsRes.payload?.data?.permissions) {
        const permissionsArray = permsRes.payload.data.permissions as string[];
        const permissionsMap: Record<string, boolean> = {};
        permissionsArray.forEach((code) => {
          permissionsMap[code] = true;
        });
        await setPermissionsCookie(permissionsMap, accessExp);
      }
    } catch (err) {
      console.error("[/api/auth/mfa-verify] Error fetching permissions:", err);
    }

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
    return NextResponse.json({ message: err?.message ?? "Erro ao verificar MFA" }, { status: 400 });
  }
}
