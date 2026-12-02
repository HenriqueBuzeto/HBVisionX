import { NextResponse } from "next/server";

export async function POST(
  request: Request,
  props: { params: Promise<{ branchId: string; id: string }> }
) {
  const params = await props.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const branchId = params.branchId;
  const recommendationId = params.id;

  const backendUrl = `http://localhost:5000/api/v1/branches/${branchId}/treasury/liquidity/transfers/recommendations/${recommendationId}/submit-for-approval?tenantId=${tenantId}`;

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
    message: "Solicitação enviada para a Governança de Alçadas com sucesso.",
    approvalRequestId: "f1e2d3c4-b5a6-7890-1234-567890abcdef",
    status: "PENDING_APPROVAL"
  });
}
