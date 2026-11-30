import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(
  request: Request,
  props: { params: Promise<{ id: string; divergenceId: string }> }
) {
  const params = await props.params;
  try {
    const body = await request.json();

    const { res, payload } = await fetchBackendJson({
      path: `/api/supplier-invoices/divergences/${encodeURIComponent(params.divergenceId)}/resolve`,
      method: "POST",
      body,
      requestHeaders: new Headers(request.headers)
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao resolver divergência." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}
