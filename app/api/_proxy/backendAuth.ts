import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";

export function getAccessTokenFromCookies(): string | null {
  const jar = cookies();
  const names = getAuthCookieNames();
  return jar.get(names.accessToken)?.value ?? null;
}
