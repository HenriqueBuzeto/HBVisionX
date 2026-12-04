import { NextResponse } from "next/server";

export async function GET(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";

  const backendUrl = `http://localhost:5000/api/v1/customers/${params.customerId}/clv/history?tenantId=${tenantId}`;

  try {
    const res = await fetch(backendUrl, { cache: "no-store" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock
  }

  return NextResponse.json([
    {
      calculatedAt: new Date(Date.now() - 86400000 * 90).toISOString(),
      historicalNetContribution: 5000,
      projectedClv: 9000,
      segment: "POTENTIAL_LOYALIST",
      dataHash: "OLD-HASH-9988"
    },
    {
      calculatedAt: new Date().toISOString(),
      historicalNetContribution: 8500,
      projectedClv: 15000,
      segment: "CHAMPION",
      dataHash: "NEW-HASH-1122"
    }
  ]);
}
