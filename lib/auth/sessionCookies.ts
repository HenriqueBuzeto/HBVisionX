import { cookies } from "next/headers";
import { randomBytes } from "node:crypto";

type CookieNameSet = {
  accessToken: string;
  refreshToken: string;
};

export function getAuthCookieNames(): CookieNameSet {
  const isProd = process.env.NODE_ENV === "production";
  if (isProd) {
    return {
      accessToken: "__Host-access_token",
      refreshToken: "__Host-refresh_token"
    };
  }

  return {
    accessToken: "access_token",
    refreshToken: "refresh_token"
  };
}

export function getCookieSecurityFlags() {
  const isProd = process.env.NODE_ENV === "production";
  return {
    secure: isProd,
    sameSite: "lax" as const,
    path: "/" as const
  };
}

export function generateCsrfToken(): string {
  return randomBytes(32).toString("base64url");
}

export async function setCsrfCookie(token: string, maxAgeSeconds: number) {
  const jar = await cookies();
  const flags = getCookieSecurityFlags();

  jar.set("XSRF-TOKEN", token, {
    httpOnly: false,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: maxAgeSeconds
  });
}

export async function setAuthCookies(input: {
  accessToken: string;
  refreshToken: string;
  accessMaxAgeSeconds: number;
  refreshMaxAgeSeconds: number;
}) {
  const jar = await cookies();
  const names = getAuthCookieNames();
  const flags = getCookieSecurityFlags();

  jar.set(names.accessToken, input.accessToken, {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: input.accessMaxAgeSeconds
  });

  jar.set(names.refreshToken, input.refreshToken, {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: input.refreshMaxAgeSeconds
  });
}

export function applyAuthCookiesToResponse(
  response: { cookies: { set: (name: string, value: string, options?: any) => void } },
  input: {
    accessToken: string;
    refreshToken: string;
    accessMaxAgeSeconds: number;
    refreshMaxAgeSeconds: number;
  }
) {
  const names = getAuthCookieNames();
  const flags = getCookieSecurityFlags();

  response.cookies.set(names.accessToken, input.accessToken, {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: input.accessMaxAgeSeconds
  });

  response.cookies.set(names.refreshToken, input.refreshToken, {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: input.refreshMaxAgeSeconds
  });
}
export async function setPermissionsCookie(permissions: Record<string, boolean>, maxAgeSeconds: number) {
  const jar = await cookies();
  const flags = getCookieSecurityFlags();

  // Comprimir: salvar apenas permissões TRUE
  const compressed: Record<string, boolean> = {};
  Object.entries(permissions).forEach(([key, value]) => {
    if (value === true) {
      compressed[key] = true;
    }
  });

  const value = encodeURIComponent(JSON.stringify(compressed));

  jar.set("user_permissions", value, {
    httpOnly: false, // Frontend precisa ler
    secure: flags.secure,
    sameSite: "strict",
    path: "/",
    maxAge: maxAgeSeconds
  });
}

export async function clearPermissionsCookie() {
  const jar = await cookies();
  const flags = getCookieSecurityFlags();

  jar.set("user_permissions", "", {
    httpOnly: false,
    secure: flags.secure,
    sameSite: "strict",
    path: "/",
    maxAge: 0
  });
}

export async function clearAuthCookies() {
  const jar = await cookies();
  const names = getAuthCookieNames();
  const flags = getCookieSecurityFlags();

  jar.set(names.accessToken, "", {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  jar.set(names.refreshToken, "", {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  jar.set("XSRF-TOKEN", "", {
    httpOnly: false,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  await clearPermissionsCookie();
}

export function applyClearAuthCookiesToResponse(
  response: { cookies: { set: (name: string, value: string, options?: any) => void } }
) {
  const names = getAuthCookieNames();
  const flags = getCookieSecurityFlags();

  response.cookies.set(names.accessToken, "", {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  response.cookies.set(names.refreshToken, "", {
    httpOnly: true,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  response.cookies.set("XSRF-TOKEN", "", {
    httpOnly: false,
    secure: flags.secure,
    sameSite: flags.sameSite,
    path: flags.path,
    maxAge: 0
  });

  response.cookies.set("user_permissions", "", {
    httpOnly: false,
    secure: flags.secure,
    sameSite: "strict",
    path: "/",
    maxAge: 0
  });
}
