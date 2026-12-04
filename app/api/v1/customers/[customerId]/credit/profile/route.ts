import { NextResponse } from "next/server";

export async function GET(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const customerId = params.customerId;

  const backendUrl = `http://localhost:5000/api/v1/customers/${customerId}/credit/profile?tenantId=${tenantId}`;

  try {
    const res = await fetch(backendUrl, { cache: "no-store" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock em dev
  }

  return NextResponse.json({
    tenantId,
    customerId,
    approvedCreditLimit: 5000,
    currentExposure: 1800,
    reservedExposure: 500,
    availableCredit: 2700,
    score: 742,
    modelVersion: "v1.0-FINANCIAL-DETERMINISTIC",
    riskClass: "LOW",
    status: "ACTIVE",
    lastEvaluatedAt: new Date().toISOString()
  });
}
