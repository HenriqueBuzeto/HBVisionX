import { NextResponse, type NextRequest } from "next/server";

export function middleware(request: NextRequest) {
  // UX prefilter only. Authentication and permissions remain mandatory in the API.
  const prod = process.env.NODE_ENV === "production";
  const access = request.cookies.get(prod ? "__Host-access_token" : "access_token");
  const refresh = request.cookies.get(prod ? "__Host-refresh_token" : "refresh_token");
  if (!access?.value && !refresh?.value) {
    return NextResponse.redirect(new URL("/login", request.url));
  }
  return NextResponse.next();
}

export const config = {
  matcher: ["/admin/:path*", "/admin-saas/:path*", "/administracao/:path*", "/cadastros/:path*", "/clientes/:path*", "/comercial/:path*", "/compras/:path*", "/crm/:path*", "/dashboard/:path*", "/dashboard-executivo/:path*", "/estoque/:path*", "/financeiro/:path*", "/fiscal/:path*", "/fornecedores/:path*", "/laboratorio/:path*", "/medicos/:path*", "/onboarding/:path*", "/ordens-servico/:path*", "/pdv/:path*", "/produtos/:path*", "/relatorios/:path*", "/settings/:path*", "/upgrade-plano/:path*"]
};
