import { NextResponse } from "next/server";
import { getFinanceAuth, requireFinancePermission } from "@/app/api/_finance/authz";
import {
  addCashMovement,
  computeCashSessionTotals,
  getCashSession,
  listCashMovements
} from "@/app/api/_finance/storage";
import type { CashMovementType, FinanceOrigin, PaymentMethod } from "@/lib/finance/types";
import { assertSafeMoneyCents } from "@/lib/finance/money";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { res, payload } = await fetchBackendJson({
        path: `/finance/cash-sessions/${encodeURIComponent(params.id)}/movements`,
        method: "GET",
        requestHeaders: request.headers,
        query
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        if (data && Array.isArray(data.items)) {
          return NextResponse.json({ items: data.items, totals: data.totals ?? null });
        }
        if (Array.isArray(data)) return NextResponse.json({ items: data, totals: null });
        return NextResponse.json({ items: [], totals: null });
      }
      if (res.status !== 404) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const auth = getFinanceAuth(request);
    const view = requireFinancePermission(auth, "finance.view");
    if (!view.allowed) return NextResponse.json({ message: view.reason }, { status: 403 });

    const session = await getCashSession(auth.branchId, params.id);
    if (!session) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });

    const items = await listCashMovements(auth.branchId, params.id);
    const canViewBalance = auth.role === "administrador" || auth.role === "gerente";
    const totals = canViewBalance ? await computeCashSessionTotals(auth.branchId, params.id) : null;
    return NextResponse.json({ items, totals });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/finance/cash-sessions/${encodeURIComponent(params.id)}/movements`,
        method: "POST",
        body
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        if (data && data.movement && data.totals) {
          return NextResponse.json({ movement: data.movement, totals: data.totals }, { status: 201 });
        }
        if (data && data.totals && data.item) {
          return NextResponse.json({ movement: data.item, totals: data.totals }, { status: 201 });
        }
        return NextResponse.json(data, { status: 201 });
      }
      if (res.status !== 404) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const auth = getFinanceAuth(request);
    const decision = requireFinancePermission(auth, "cash.movement.create");
    if (!decision.allowed) return NextResponse.json({ message: decision.reason }, { status: 403 });

    const session = await getCashSession(auth.branchId, params.id);
    if (!session) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    if (session.status !== "open") {
      return NextResponse.json({ message: "Caixa nÃ£o estÃ¡ aberto para movimentaÃ§Ãµes." }, { status: 409 });
    }

    const legacyBody = (body ?? {}) as {
      origin?: FinanceOrigin;
      type?: CashMovementType;
      paymentMethod?: PaymentMethod;
      grossCents?: number;
      discountCents?: number;
      increaseCents?: number;
      interestCents?: number;
      fineCents?: number;
      abatementCents?: number;
      note?: string;
      reference?: { kind: string; id: string; document?: string };
    };

    if (!legacyBody?.type) return NextResponse.json({ message: "Campo `type` Ã© obrigatÃ³rio." }, { status: 400 });
    if (!legacyBody?.paymentMethod)
      return NextResponse.json({ message: "Campo `paymentMethod` Ã© obrigatÃ³rio." }, { status: 400 });

    const grossCents = assertSafeMoneyCents(Number(legacyBody.grossCents ?? 0));
    if (grossCents <= 0) return NextResponse.json({ message: "Informe um valor vÃ¡lido." }, { status: 400 });

    const movement = await addCashMovement({
      branchId: auth.branchId,
      sessionId: session.id,
      createdByUserId: auth.userId,
      createdBy: auth.name,
      origin: legacyBody.origin ?? "manual",
      type: legacyBody.type,
      paymentMethod: legacyBody.paymentMethod,
      grossCents,
      discountCents: assertSafeMoneyCents(Number(legacyBody.discountCents ?? 0)),
      increaseCents: assertSafeMoneyCents(Number(legacyBody.increaseCents ?? 0)),
      interestCents: assertSafeMoneyCents(Number(legacyBody.interestCents ?? 0)),
      fineCents: assertSafeMoneyCents(Number(legacyBody.fineCents ?? 0)),
      abatementCents: assertSafeMoneyCents(Number(legacyBody.abatementCents ?? 0)),
      note: legacyBody.note,
      reference: legacyBody.reference
    });

    const totals = await computeCashSessionTotals(auth.branchId, session.id);
    return NextResponse.json({ movement, totals }, { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
