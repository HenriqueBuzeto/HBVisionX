import { NextResponse } from "next/server";
import { clearAuthCookies, clearPermissionsCookie, getAuthCookieNames } from "@/lib/auth/sessionCookies";
import { cookies } from "next/headers";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST() {
  try {
    const jar = await cookies();
    const names = getAuthCookieNames();
    const refreshToken = jar.get(names.refreshToken)?.value;

    if (refreshToken) {
      await fetchBackendJson({
        path: "/auth/logout",
        method: "POST",
        requestHeaders: undefined,
        body: { refreshToken }
      }).catch(() => null);
    }

    await clearAuthCookies();
    await clearPermissionsCookie();
    return NextResponse.json({ success: true, data: null }, { status: 200 });
  } catch (err: any) {
    await clearAuthCookies();
    await clearPermissionsCookie();
    return NextResponse.json({ success: true, data: null }, { status: 200 });
  }
}
