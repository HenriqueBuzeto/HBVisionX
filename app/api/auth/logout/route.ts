import { NextResponse } from "next/server";
import { clearAuthCookies, clearPermissionsCookie, getAuthCookieNames } from "@/lib/auth/sessionCookies";
import { cookies } from "next/headers";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST() {
  try {
    const jar = cookies();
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

    clearAuthCookies();
    clearPermissionsCookie();
    return NextResponse.json({ success: true, data: null }, { status: 200 });
  } catch (err: any) {
    clearAuthCookies();
    clearPermissionsCookie();
    return NextResponse.json({ success: true, data: null }, { status: 200 });
  }
}
