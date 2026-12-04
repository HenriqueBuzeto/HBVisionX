import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { NextResponse } from "next/server";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/quotes/${params.id}/pdf`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (res.ok && payload) {
      return new NextResponse(payload, {
        status: 200,
        headers: {
          "Content-Type": "application/pdf",
          "Content-Disposition": `inline; filename="orcamento_${params.id}.pdf"`
        }
      });
    }

    return jsonBackendError({ res, payload, defaultMessage: "Falha ao gerar PDF do orÃ§amento" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message },
      defaultMessage: "Erro interno no proxy de PDF"
    });
  }
}
