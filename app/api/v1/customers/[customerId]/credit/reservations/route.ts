import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const body = await request.json();
  const backendUrl = `http://localhost:5000/api/v1/customers/${params.customerId}/credit/reservations`;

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
    reservationId: "res-mock-123456789",
    customerId: params.customerId,
    reservedAmount: body.amount || 0,
    status: "ACTIVE",
    reservedAt: new Date().toISOString(),
    expiresAt: new Date(Date.now() + 15 * 60000).toISOString(),
    isReusedExisting: false
  });
}
