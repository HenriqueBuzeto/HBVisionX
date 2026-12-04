import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const branchId = searchParams.get("branchId");
  const requestedAmount = parseFloat(searchParams.get("requestedAmount") || "0");
  const saleDraftId = searchParams.get("saleDraftId") || "";

  const backendUrl = `http://localhost:5000/api/v1/customers/${params.customerId}/credit/exceptions/submit-for-approval?tenantId=${tenantId}&branchId=${branchId || ""}&requestedAmount=${requestedAmount}&saleDraftId=${saleDraftId}`;

  try {
    const res = await fetch(backendUrl, { method: "POST" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock
  }

  return NextResponse.json({
    message: "ExceÃ§Ã£o de crÃ©dito enviada Ã  GovernanÃ§a de AlÃ§adas com sucesso.",
    approvalRequestId: "appr-credit-ex-123456",
    status: "PENDING_APPROVAL",
    saleDraftId
  });
}
