import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";

export async function getAccessTokenFromCookies(requestHeaders?: Headers): Promise<string | null> {
  try {
    const jar = await cookies();
    const names = getAuthCookieNames();
    const token = jar.get(names.accessToken)?.value ?? jar.get("access_token")?.value ?? jar.get("__Host-access_token")?.value ?? jar.get("token")?.value ?? jar.get("auth_token")?.value;
    if (token) return token;
  } catch {}

  if (requestHeaders) {
    const authHeader = requestHeaders.get("authorization") || requestHeaders.get("Authorization");
    if (authHeader) {
      return authHeader.replace(/^Bearer\s+/i, "");
    }
    const rawCookie = requestHeaders.get("cookie") ?? "";
    const match = rawCookie.match(/(?:access_token|accessToken|__Host-access_token|token|auth_token)=([^;]+)/);
    if (match) return decodeURIComponent(match[1]);
  }

  return null;
}

