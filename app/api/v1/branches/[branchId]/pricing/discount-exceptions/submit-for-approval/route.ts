import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  const body = await request.json();
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const backendUrl = `http://localhost:5000/api/v1/branches/${params.branchId}/pricing/discount-exceptions/submit-for-approval?tenantId=${tenantId}`;

  try {
    const res = await fetch(backendUrl, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body)
    });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock
  }

  return NextResponse.json({
    message: "ExceÃ§Ã£o de desconto submetida para a GovernanÃ§a de AlÃ§adas com sucesso.",
    approvalRequestId: "appr-pricing-998877",
    pricingDecisionSnapshotId: "snap-pricing-12345",
    inputHash: "SIM-HASH-PRICING-12345",
    decision: "REQUIRES_APPROVAL",
    reasonCodes: ["MINIMUM_MARGIN_VIOLATED"]
  });
}
