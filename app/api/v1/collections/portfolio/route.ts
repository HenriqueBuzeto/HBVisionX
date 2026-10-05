import { NextResponse } from "next/server";

export async function GET(request: Request) {
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const branchId = searchParams.get("branchId");

  const backendUrl = `http://localhost:5000/api/v1/collections/portfolio?tenantId=${tenantId}${branchId ? `&branchId=${branchId}` : ""}`;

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
    branchId: branchId || null,
    totalOutstanding: 45000,
    totalOverdue: 12500,
    totalOverdueCustomers: 8,
    activePromisesCount: 3,
    brokenPromisesCount: 1,
    activeAgreementsCount: 2,
    evaluatedAt: new Date().toISOString()
  });
}
