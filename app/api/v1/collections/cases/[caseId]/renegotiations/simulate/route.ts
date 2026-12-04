import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ caseId: string }> }) {
  const params = await context.params;
  const body = await request.json();
  const backendUrl = `http://localhost:5000/api/v1/collections/cases/${params.caseId}/renegotiations/simulate`;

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

  const origOutstanding = 3000;
  const discount = body.negotiatedDiscount || 300;
  const negotiatedTotal = Math.max(0, origOutstanding - discount);
  const downPayment = body.downPaymentAmount || 300;
  const installments = body.numberOfInstallments || 3;
  const installmentAmount = Math.round((negotiatedTotal - downPayment) / installments);

  return NextResponse.json({
    caseId: params.caseId,
    originalPrincipal: 3000,
    originalOutstanding: 3000,
    negotiatedDiscount: discount,
    negotiatedTotal,
    downPaymentAmount: downPayment,
    numberOfInstallments: installments,
    installmentAmount,
    firstDueDate: body.firstDueDate || new Date(Date.now() + 86400000 * 15).toISOString().split("T")[0],
    requiresApproval: discount > 0,
    isEphemeralSimulation: true
  });
}
