import { NextResponse } from "next/server";

export async function GET(request: Request, props: { params: Promise<{ branchId: string }> }) {
  const params = await props.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const backendUrl = `http://localhost:5000/api/v1/branches/${params.branchId}/pricing/policy/effective?tenantId=${tenantId}`;

  try {
    const res = await fetch(backendUrl, { cache: "no-store" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock
  }

  return NextResponse.json({
    tenantId,
    branchId: params.branchId,
    policyName: "Política Geral de Margem Óptica 2026",
    policyVersion: "1.0",
    scope: "TENANT",
    priority: 100,
    minimumContributionPercent: 20.0,
    maximumAutomaticDiscountPercent: 15.0,
    allowBelowCost: false,
    requiresApprovalBelowMargin: true,
    latestRevisionVersion: "1.0-2026",
    effectiveFrom: new Date().toISOString()
  });
}
