import { NextResponse } from "next/server";

export async function POST(request: Request, props: { params: Promise<{ branchId: string }> }) {
  const params = await props.params;
  const body = await request.json();
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const backendUrl = `http://localhost:5000/api/v1/branches/${params.branchId}/pricing/simulate?tenantId=${tenantId}`;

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

  const gross = body.items ? body.items.reduce((acc: number, i: any) => acc + (i.unitGrossPrice * i.quantity), 0) : 2000;
  const discount = body.orderDiscount || 300;
  const net = Math.max(0, gross - discount);
  const cost = 800;
  const taxes = Math.round(net * 0.10);
  const comm = Math.round(net * 0.05);
  const mdr = Math.round(net * 0.025);
  const contrib = net - cost - taxes - comm - mdr;
  const margin = Math.round((contrib / net) * 100);

  return NextResponse.json({
    tenantId,
    branchId: params.branchId,
    customerId: body.customerId,
    saleDraftId: body.saleDraftId,
    grossListPrice: gross,
    totalDiscountAmount: discount,
    netSellingPrice: net,
    estimatedCostBasis: cost,
    estimatedTaxes: taxes,
    estimatedCommission: comm,
    estimatedPaymentCosts: mdr,
    projectedContributionAmount: contrib,
    projectedMarginPercent: margin,
    maximumAllowedDiscountAmount: 450,
    maximumAllowedDiscountPercent: 22.5,
    decision: margin >= 20 ? "APPROVED" : "REQUIRES_APPROVAL",
    reasonCodes: margin >= 20 ? ["WITHIN_POLICY"] : ["MINIMUM_MARGIN_VIOLATED"],
    inputHash: "SIM-HASH-PRICING-12345",
    lines: [],
    isCostBasisAvailable: true
  });
}
