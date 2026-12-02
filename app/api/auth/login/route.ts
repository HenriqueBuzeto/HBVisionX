import { NextResponse } from "next/server";
import {
  generateCsrfToken,
  setAuthCookies,
  setCsrfCookie,
  setPermissionsCookie
} from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

type LoginRequest = {
  email: string;
  password: string;
  companyCode?: string;
  rememberMe?: boolean;
};

export async function POST(request: Request) {
  try {
    const body = (await request.json()) as LoginRequest;

    const { res, payload } = await fetchBackendJson({
      path: "/auth/login",
      method: "POST",
      requestHeaders: request.headers,
      body: {
        email: body.email,
        password: body.password,
        companyCode: body.companyCode,
        rememberMe: body.rememberMe ?? false
      }
    });


    if (res.status === 502 && (payload as any)?.message === "fetch failed") {
      throw new Error("fetch failed");
    }

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao autenticar" }, { status: res.status });
    }

    if (payload?.requiresMfa) {
      return NextResponse.json({
        requiresMfa: true,
        mfaToken: payload.mfaToken
      }, { status: 200 });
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

    // Buscar permissões do novo usuário logado e salvar em cookie
    try {
      const permsHeaders = new Headers(request.headers);
      permsHeaders.set("Authorization", `Bearer ${accessToken}`);
      if (data?.user?.tenantId) {
        permsHeaders.set("X-Tenant-Id", String(data.user.tenantId));
      }

      const permsRes = await fetchBackendJson({
        path: "/permissions/my",
        method: "GET",
        requestHeaders: permsHeaders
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
      // Se falhar ao buscar permissões, continua sem elas
      console.error("[/api/auth/login] Error fetching permissions:", err);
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
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
