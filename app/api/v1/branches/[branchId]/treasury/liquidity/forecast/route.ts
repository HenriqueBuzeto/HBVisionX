import { NextResponse } from "next/server";

export async function GET(request: Request, props: { params: Promise<{ branchId: string }> }) {
  const params = await props.params;
  const { searchParams } = new URL(request.url);
  const tenantId = searchParams.get("tenantId") || "a1b2c3d4-e5f6-7890-1234-567890abcdef";
  const horizonDays = parseInt(searchParams.get("horizonDays") || "30", 10);
  const branchId = params.branchId;

  const backendUrl = `http://localhost:5000/api/v1/branches/${branchId}/treasury/liquidity/forecast?tenantId=${tenantId}&horizonDays=${horizonDays}`;

  try {
    const res = await fetch(backendUrl, { cache: "no-store" });
    if (res.ok) {
      const data = await res.json();
      return NextResponse.json(data);
    }
  } catch (err) {
    // Fallback Mock para ambiente de desenvolvimento/teste de UI
  }

  const mockDailyCurve = [];
  let currentConfirmed = 100000;
  let currentExpected = 100000;

  for (let i = 0; i < horizonDays; i++) {
    const dt = new Date();
    dt.setDate(dt.getDate() + i);
    const dateStr = dt.toISOString().split("T")[0];

    const confIn = i % 5 === 0 ? 15000 : 0;
    const highIn = 5000;
    const probIn = 2000;
    const commOut = 4000;

    currentConfirmed = currentConfirmed + confIn - commOut;
    currentExpected = currentExpected + confIn + highIn + probIn - commOut;

    const netDeficitOrSurplus = currentExpected - 50000;
    const status = currentExpected < 0 ? "CRITICAL" : currentExpected < 50000 ? "DEFICIT" : "HEALTHY";

    mockDailyCurve.push({
      date: dateStr,
      dayIndex: i + 1,
      horizon: i <= 1 ? 1 : i <= 7 ? 7 : i <= 15 ? 15 : i <= 30 ? 30 : 60,
      openingBalance: currentExpected - (confIn + highIn + probIn) + commOut,
      confirmedInflows: confIn,
      highConfidenceInflows: highIn,
      probableInflows: probIn,
      scenarioInflows: 0,
      committedOutflows: commOut,
      expectedOutflows: 0,
      liquidityConfirmed: currentConfirmed,
      liquidityExpected: currentExpected,
      liquidityStressed: currentExpected * 0.85,
      targetMinimumCash: 50000,
      netDeficitOrSurplus,
      status
    });
  }

  const mockRecommendations = [
    {
      sourceAccountId: "b9a1c2d3-e4f5-6789-0123-456789abcdef",
      destinationAccountId: "c0b2d3e4-f5a6-7890-1234-567890abcdef",
      sourceBranchId: null,
      destinationBranchId: branchId,
      recommendedAmount: 35000,
      expectedImpactDate: new Date(Date.now() + 86400000 * 5).toISOString().split("T")[0],
      reasonCode: "PREVENT_LIQUIDITY_DEFICIT",
      explanation: "Transferência recomendada da Matriz para evitar violação do caixa mínimo no D+5.",
      projectedDeficitBefore: -25000,
      projectedDeficitAfter: 10000,
      recommendationScore: 94.5,
      status: "SUGGESTED"
    }
  ];

  return NextResponse.json({
    tenantId,
    branchId,
    asOfDate: new Date().toISOString().split("T")[0],
    cutoffAt: new Date().toISOString(),
    snapshotDataHash: "SHA256-FULL-64-CHARS-TEST-MOCK-TREASURY-LIQUIDITY-HASH-VAL-123456",
    currentBankBalance: 95000,
    currentPhysicalCashBalance: 5000,
    currentImmediateAvailability: 100000,
    effectiveMinimumCashPolicy: 50000,
    dailyCurve: mockDailyCurve,
    recommendations: mockRecommendations,
    isStressSimulation: false
  });
}
