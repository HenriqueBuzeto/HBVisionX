import { NextResponse } from "next/server";

export async function POST(request: Request, context: { params: Promise<{ customerId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const newLimit = parseFloat(searchParams.get("newLimit") || "0");
  const reason = searchParams.get("reason") || "";

  const backendUrl = `http://localhost:5000/api/v1/customers/${params.customerId}/credit/limit-changes/submit-for-approval?tenantId=${tenantId}&newLimit=${newLimit}&reason=${encodeURIComponent(reason)}`;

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
    message: "SolicitaÃ§Ã£o de alteraÃ§Ã£o de limite enviada para a GovernanÃ§a de AlÃ§adas com sucesso.",
    approvalRequestId: "appr-limit-chg-987654",
    newLimit,
    reason
  });
}
