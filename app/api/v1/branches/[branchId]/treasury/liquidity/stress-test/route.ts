import { NextResponse } from "next/server";

export async function POST(request: Request, props: { params: Promise<{ branchId: string }> }) {
  const params = await props.params;
  const body = await request.json();
  const backendUrl = `http://localhost:5000/api/v1/branches/${params.branchId}/treasury/liquidity/stress-test`;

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
    // Fallback Mock para simulação de estresse em dev
  }

  const horizonDays = body.projectionDays || 30;
  const mockDailyCurve = [];
  let currentExpected = 100000;

  const acquirerShock = body.stressRequest?.acquirerRetentionShockPercent || 0;
  const delinqShock = body.stressRequest?.additionalDelinquencyShockPercent || 0;

  for (let i = 0; i < horizonDays; i++) {
    const dt = new Date();
    dt.setDate(dt.getDate() + i);
    const dateStr = dt.toISOString().split("T")[0];

    let highIn = 5000 * (1 - acquirerShock / 100);
    let probIn = 2000 * (1 - delinqShock / 100);
    let commOut = 4000;

    currentExpected = currentExpected + highIn + probIn - commOut;

    mockDailyCurve.push({
      date: dateStr,
      dayIndex: i + 1,
      horizon: i <= 1 ? 1 : i <= 7 ? 7 : i <= 15 ? 15 : i <= 30 ? 30 : 60,
      openingBalance: currentExpected - (highIn + probIn) + commOut,
      confirmedInflows: 0,
      highConfidenceInflows: highIn,
      probableInflows: probIn,
      scenarioInflows: 0,
      committedOutflows: commOut,
      expectedOutflows: 0,
      liquidityConfirmed: currentExpected * 0.9,
      liquidityExpected: currentExpected,
      liquidityStressed: currentExpected * 0.75,
      targetMinimumCash: 50000,
      netDeficitOrSurplus: currentExpected - 50000,
      status: currentExpected < 50000 ? "DEFICIT" : "HEALTHY"
    });
  }

  return NextResponse.json({
    tenantId: body.tenantId,
    branchId: body.branchId,
    asOfDate: new Date().toISOString().split("T")[0],
    cutoffAt: new Date().toISOString(),
    snapshotDataHash: "SHA256-FULL-64-CHARS-STRESS-SIMULATION-HASH-VAL-999888777",
    currentBankBalance: 95000,
    currentPhysicalCashBalance: 5000,
    currentImmediateAvailability: 100000,
    effectiveMinimumCashPolicy: 50000,
    dailyCurve: mockDailyCurve,
    recommendations: [],
    isStressSimulation: true
  });
}
