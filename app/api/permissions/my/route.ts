// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Rota proxy mantida para compatibilidade mas endpoint está desativado.
// Futuramente refazer RBAC do zero com nova arquitetura.

import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

/*
export async function GET(request: NextRequest) {
  const { res, payload } = await fetchBackendJson({
    path: "/permissions/my",
    method: "GET",
    requestHeaders: request.headers,
  });

  // Retornar resposta do backend diretamente
  return NextResponse.json(payload, { status: res.status });
}
*/

// LEGACY_RBAC - Endpoint desativado, retorna 404
export async function GET(request: NextRequest) {
  return NextResponse.json({ error: "Endpoint desativado" }, { status: 404 });
}
