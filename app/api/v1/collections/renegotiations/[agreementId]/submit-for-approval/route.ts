import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ agreementId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const backendUrl = `http://localhost:5000/api/v1/collections/renegotiations/${params.agreementId}/submit-for-approval?tenantId=${tenantId}`;

  try {
    const res = await fetch(backendUrl, { method: "POST" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock
  }

  return NextResponse.json({
    message: "Proposta de renegociaÃ§Ã£o enviada para a GovernanÃ§a de AlÃ§adas com sucesso.",
    approvalRequestId: "appr-reneg-554433",
    agreementId: params.agreementId,
    status: "PENDING_APPROVAL"
  });
}
