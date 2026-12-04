import { NextResponse } from "next/server";
import { getFinanceAuth, requireFinancePermission } from "@/app/api/_finance/authz";
import {
  computeCashSessionTotals,
  createFinanceAuditEntry,
  getCashSession,
  patchCashSession,
  sumByMethodCents
} from "@/app/api/_finance/storage";
import type { PaymentMethod } from "@/lib/finance/types";
import { assertSafeMoneyCents } from "@/lib/finance/money";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/finance/cash-sessions/${encodeURIComponent(params.id)}/close`,
        method: "POST",
        body
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return NextResponse.json(data);
      }
      if (res.status !== 404) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const auth = getFinanceAuth(request);
    const decision = requireFinancePermission(auth, "cash.close");
    if (!decision.allowed) return NextResponse.json({ message: decision.reason }, { status: 403 });

    const session = await getCashSession(auth.branchId, params.id);
    if (!session) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    if (session.status !== "open") {
      return NextResponse.json({ message: "Caixa jÃ¡ estÃ¡ fechado." }, { status: 409 });
    }

    const legacyBody = (body ?? {}) as {
      expectedByMethodCents?: Partial<Record<PaymentMethod, number>>;
      countedByMethodCents?: Partial<Record<PaymentMethod, number>>;
      closingNote?: string;
      justification?: string;
      differenceApprovalThresholdCents?: number;
    };

    const totals = await computeCashSessionTotals(auth.branchId, session.id);

    const expectedByMethod: Partial<Record<PaymentMethod, number>> = totals.byMethodCents;
    const countedByMethod: Partial<Record<PaymentMethod, number>> = legacyBody.countedByMethodCents ?? {};

    const normalizedExpected: Partial<Record<PaymentMethod, number>> = {};
    const normalizedCounted: Partial<Record<PaymentMethod, number>> = {};

    for (const [k, v] of Object.entries(expectedByMethod)) {
      normalizedExpected[k as PaymentMethod] = assertSafeMoneyCents(Number(v ?? 0));
    }
    for (const [k, v] of Object.entries(countedByMethod)) {
      normalizedCounted[k as PaymentMethod] = assertSafeMoneyCents(Number(v ?? 0));
    }

    const diffByMethod: Partial<Record<PaymentMethod, number>> = {};
    const methods = new Set<PaymentMethod>([
      ...(Object.keys(normalizedExpected) as PaymentMethod[]),
      ...(Object.keys(normalizedCounted) as PaymentMethod[])
    ]);

    for (const m of methods) {
      diffByMethod[m] = assertSafeMoneyCents(Number(normalizedCounted[m] ?? 0) - Number(normalizedExpected[m] ?? 0));
    }

    const totalDiff = sumByMethodCents(diffByMethod);
    const threshold = assertSafeMoneyCents(Number(legacyBody.differenceApprovalThresholdCents ?? 0));

    const requiresApproval = threshold > 0 && Math.abs(totalDiff) > threshold;
    if (totalDiff !== 0 && !(legacyBody.justification ?? "").trim()) {
      return NextResponse.json(
        { message: "Justificativa Ã© obrigatÃ³ria quando houver diferenÃ§a no fechamento." },
        { status: 400 }
      );
    }

    const audit = createFinanceAuditEntry({
      action: "CASH_CLOSE",
      userId: auth.userId,
      userName: auth.name,
      note: legacyBody.justification ?? legacyBody.closingNote
    });

    const res = await patchCashSession(auth.branchId, session.id, session.version, {
      status: "closed",
      closedAt: new Date().toISOString(),
      closedBy: auth.name,
      closedByUserId: auth.userId,
      closingNote: legacyBody.closingNote,
      expectedByMethodCents: normalizedExpected,
      countedByMethodCents: normalizedCounted,
      differenceByMethodCents: diffByMethod,
      requiresApproval,
      approvalStatus: requiresApproval ? "pending" : "approved"
    }, audit);

    if (res.conflict) {
      return NextResponse.json({ message: "Conflito de versÃ£o (registro foi alterado).", current: res.current }, { status: 409 });
    }

    // Se o usuÃ¡rio nÃ£o tem permissÃ£o para ver saldo, omite totals do retorno
    const canViewBalance = auth.role === "administrador" || auth.role === "gerente";
    if (!canViewBalance) {
      return NextResponse.json({ session: res.session });
    }

    return NextResponse.json({ session: res.session, totals });
  } catch (err: any) {
    if (err?.message === "NotFound") return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
