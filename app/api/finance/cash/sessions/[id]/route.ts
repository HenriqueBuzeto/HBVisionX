import { NextResponse } from "next/server";
import { getFinanceAuth, requireFinancePermission } from "@/app/api/_finance/authz";
import { getCashSession } from "@/app/api/_finance/storage";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/finance/cash-sessions/${encodeURIComponent(params.id)}`,
        method: "GET"
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return NextResponse.json(data);
      }
      if (res.status !== 404) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const auth = getFinanceAuth(request);
    const view = requireFinancePermission(auth, "finance.view");
    if (!view.allowed) return NextResponse.json({ message: view.reason }, { status: 403 });

    const session = await getCashSession(auth.branchId, params.id);
    if (!session) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    return NextResponse.json(session);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
