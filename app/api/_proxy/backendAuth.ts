import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";

export async function getAccessTokenFromCookies(requestHeaders?: Headers): Promise<string | null> {
  const name = getAuthCookieNames().accessToken;
  try {
    const jar = await cookies();
    const token = jar.get(name)?.value;
    if (token) return token;
  } catch {}

  if (requestHeaders) {
    const authHeader = requestHeaders.get("authorization");
    if (authHeader) {
      const match = /^Bearer\s+(\S+)$/i.exec(authHeader);
      return match?.[1] ?? null;
    }
    const entry = (requestHeaders.get("cookie") ?? "").split(";")
      .map(value => value.trim()).find(value => value.startsWith(name + "="));
    if (entry) {
      try { return decodeURIComponent(entry.slice(name.length + 1)) || null; }
      catch { return null; }
    }
  }

  return null;
}

export const getAccessTokenFromCookiesAsync = getAccessTokenFromCookies;
