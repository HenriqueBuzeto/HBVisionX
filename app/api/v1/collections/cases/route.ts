import { NextResponse } from "next/server";

export async function GET(request: Request) {
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const branchId = searchParams.get("branchId");

  const backendUrl = `http://localhost:5000/api/v1/collections/cases?tenantId=${tenantId}${branchId ? `&branchId=${branchId}` : ""}`;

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
      id: "case-101",
      customerId: "c1b2c3d4-e5f6-7890-1234-567890abcdef",
      totalOutstanding: 4500,
      totalOverdue: 2500,
      oldestOverdueDays: 28,
      status: "OPEN",
      hasActivePromise: false
    },
    {
      id: "case-102",
      customerId: "c2b3c4d5-e6f7-8901-2345-678901abcdef",
      totalOutstanding: 3000,
      totalOverdue: 1200,
      oldestOverdueDays: 12,
      status: "PROMISE_ACTIVE",
      hasActivePromise: true
    }
  ]);
}
