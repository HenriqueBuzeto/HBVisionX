import { NextResponse } from "next/server";
import { getFinanceAuth, requireFinancePermission } from "@/app/api/_finance/authz";
import { openCashSession, listCashSessions } from "@/app/api/_finance/storage";
import type { PaymentMethod } from "@/lib/finance/types";
import { assertSafeMoneyCents } from "@/lib/finance/money";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { res, payload } = await fetchBackendJson({
        path: "/finance/cash-sessions",
        method: "GET",
        query
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        if (data && Array.isArray(data.items)) return NextResponse.json({ items: data.items });
        if (Array.isArray(data)) return NextResponse.json({ items: data });
        return NextResponse.json({ items: [] });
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

    const url = new URL(request.url);
    const status = (url.searchParams.get("status") ?? "").trim().toLowerCase();
    const items = await listCashSessions(auth.branchId);
    const filtered = status ? items.filter((s) => s.status === status) : items;
    return NextResponse.json({ items: filtered });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: Request) {
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: "/finance/cash-sessions",
        method: "POST",
        body
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return NextResponse.json(data, { status: 201 });
      }
      if (res.status !== 404) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }
    } catch {
      // fallback to legacy implementation
    }

    const auth = getFinanceAuth(request);
    const decision = requireFinancePermission(auth, "cash.open");
    if (!decision.allowed) return NextResponse.json({ message: decision.reason }, { status: 403 });

    const legacyBody = (body ?? {}) as {
      cashId?: string;
      cashLabel?: string;
      operatorUserId?: string;
      operatorName?: string;
      shift?: string;
      openingNote?: string;
      initialByMethodCents?: Partial<Record<PaymentMethod, number>>;
    };

    if (!legacyBody?.cashId)
      return NextResponse.json({ message: "Campo `cashId` é obrigatório." }, { status: 400 });

    const initialByMethodCents: Partial<Record<PaymentMethod, number>> =
      legacyBody.initialByMethodCents ?? {};
    const normalized: Partial<Record<PaymentMethod, number>> = {};
    for (const [k, v] of Object.entries(initialByMethodCents)) {
      normalized[k as PaymentMethod] = assertSafeMoneyCents(Number(v ?? 0));
    }

    const session = await openCashSession({
      branchId: auth.branchId,
      cashId: legacyBody.cashId,
      cashLabel: legacyBody.cashLabel,
      operatorUserId: legacyBody.operatorUserId ?? auth.userId,
      operatorName: legacyBody.operatorName ?? auth.name,
      openedByUserId: auth.userId,
      openedBy: auth.name,
      shift: legacyBody.shift,
      openingNote: legacyBody.openingNote,
      initialByMethodCents: normalized
    });

    return NextResponse.json(session, { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
