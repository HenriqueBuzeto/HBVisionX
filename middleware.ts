import { NextResponse } from "next/server";
import type { NextRequest } from "next/server";

export function middleware(request: NextRequest) {
  // Desabilitar middleware temporariamente para evitar erro de RedirectErrorBoundary
  return NextResponse.next();
}

export const config = {
  matcher: []
};
