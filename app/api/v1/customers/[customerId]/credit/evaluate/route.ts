import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const body = await request.json();
  const backendUrl = `http://localhost:5000/api/v1/customers/${params.customerId}/credit/evaluate`;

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

  const requestedAmount = body.requestedCreditAmount || 0;
  const isCreditMethod = body.paymentMethodCode === "CARNE_PROPRIO" || body.paymentMethodCode === "BOLETO_FATURADO" || body.paymentMethodCode === "CREDIARIO_PROPRIO";
  const effectiveRequested = isCreditMethod ? requestedAmount : 0;

  const approvedLimit = 5000;
  const currentExposure = 1800;
  const reservedExposure = 500;
  const availableCredit = 2700;
  const projectedExposure = currentExposure + reservedExposure + effectiveRequested;
  const excessAmount = Math.max(0, projectedExposure - approvedLimit);

  const decision = excessAmount > 0 ? "REQUIRES_APPROVAL" : "APPROVED";

  return NextResponse.json({
    decision,
    reasonCodes: excessAmount > 0 ? ["LIMIT_EXCEEDED"] : ["AVAILABLE_CREDIT_SUFFICIENT"],
    approvedLimit,
    currentExposure,
    reservedExposure,
    availableCredit,
    requestedCreditAmount: effectiveRequested,
    projectedExposure,
    excessAmount,
    score: 742,
    riskClass: "LOW",
    policyVersion: "1.0",
    requiresApproval: excessAmount > 0
  });
}
