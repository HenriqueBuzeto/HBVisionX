import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ caseId: string }> }) {
  const params = await context.params;
  const body = await request.json();
  const backendUrl = `http://localhost:5000/api/v1/collections/cases/${params.caseId}/promises`;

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
    id: "promise-mock-998877",
    tenantId: body.tenantId,
    customerId: body.customerId,
    collectionCaseId: params.caseId,
    promisedAmount: body.promisedAmount,
    promisedDate: body.promisedDate,
    status: "PENDING",
    suppressionLevel: "AGGRESSIVE_ACTIONS"
  });
}
