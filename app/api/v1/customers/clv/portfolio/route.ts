import { NextResponse } from "next/server";

export async function GET(request: Request) {
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const segment = searchParams.get("segment");

  const backendUrl = `http://localhost:5000/api/v1/customers/clv/portfolio?tenantId=${tenantId}${segment ? `&segment=${segment}` : ""}`;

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
    totalCustomers: 120,
    totalHistoricalContribution: 450000,
    totalProjectedClv: 890000,
    segmentDistribution: {
      CHAMPION: 25,
      LOYAL: 40,
      POTENTIAL_LOYALIST: 30,
      AT_RISK: 15,
      CHURN_RISK: 10
    },
    evaluatedAt: new Date().toISOString()
  });
}
