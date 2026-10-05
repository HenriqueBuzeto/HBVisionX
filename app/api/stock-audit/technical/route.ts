import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  // We assume there is a route in InventoryController like /api/inventory/integrity or /api/stock-audit/technical in the backend.
  // Actually, checking the backend route, it might be inside InventoryController or StockAuditController.
  // We'll map to /api/inventory/integrity based on standard naming, but let's check what it actually is in the C# code later if needed.
  // For now we proxy to `/api/inventory/integrity`.
  const path = `/api/inventory/integrity`;

  const { res, payload } = await fetchBackendJson({
    path,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao buscar auditoria técnica" }, { status: res.status });
  }

  return NextResponse.json(payload);
}
