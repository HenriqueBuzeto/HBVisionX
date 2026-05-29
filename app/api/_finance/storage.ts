import fs from "node:fs/promises";
import path from "node:path";
import { randomUUID } from "node:crypto";
import type {
  CashMovement,
  CashMovementType,
  CashSession,
  CashSessionTotals,
  FinanceAuditEntry,
  FinanceEntityStatus,
  FinanceOrigin,
  MoneyCents,
  PaymentMethod
} from "@/lib/finance/types";
import { assertSafeMoneyCents, sumCents } from "@/lib/finance/money";

type CashSessionsFile = {
  items: Record<string, CashSession>;
};

type CashMovementsFile = {
  items: Record<string, CashMovement>;
};

const FINANCE_DIR = path.join(process.cwd(), ".storage", "finance");

function nowIso() {
  return new Date().toISOString();
}

async function ensureDir(dir: string) {
  await fs.mkdir(dir, { recursive: true });
}

function branchDir(branchId: string) {
  const safe = String(branchId || "Matriz").replace(/[^a-zA-Z0-9._-]/g, "_");
  return path.join(FINANCE_DIR, safe);
}

function filePath(branchId: string, name: string) {
  return path.join(branchDir(branchId), name);
}

async function readJsonFile<T>(p: string, fallback: T): Promise<T> {
  try {
    const raw = await fs.readFile(p, "utf-8");
    const parsed = JSON.parse(raw) as T;
    return parsed ?? fallback;
  } catch (err: any) {
    if (err?.code === "ENOENT") return fallback;
    throw err;
  }
}

async function writeJsonFile<T>(p: string, data: T) {
  await fs.writeFile(p, JSON.stringify(data, null, 2), "utf-8");
}

export function createFinanceAuditEntry({
  action,
  userId,
  userName,
  note
}: {
  action: string;
  userId: string;
  userName: string;
  note?: string;
}): FinanceAuditEntry {
  return {
    id: randomUUID(),
    date: nowIso(),
    userId,
    userName,
    action,
    note
  };
}

export async function readCashSessionsFile(branchId: string): Promise<CashSessionsFile> {
  const dir = branchDir(branchId);
  await ensureDir(dir);
  return readJsonFile<CashSessionsFile>(filePath(branchId, "cash-sessions.json"), { items: {} });
}

export async function writeCashSessionsFile(branchId: string, next: CashSessionsFile) {
  const dir = branchDir(branchId);
  await ensureDir(dir);
  await writeJsonFile(filePath(branchId, "cash-sessions.json"), next);
}

export async function readCashMovementsFile(branchId: string): Promise<CashMovementsFile> {
  const dir = branchDir(branchId);
  await ensureDir(dir);
  return readJsonFile<CashMovementsFile>(filePath(branchId, "cash-movements.json"), { items: {} });
}

export async function writeCashMovementsFile(branchId: string, next: CashMovementsFile) {
  const dir = branchDir(branchId);
  await ensureDir(dir);
  await writeJsonFile(filePath(branchId, "cash-movements.json"), next);
}

export function cashMovementDirection(type: CashMovementType): "in" | "out" {
  switch (type) {
    case "withdrawal":
    case "cash_expense":
    case "refund":
    case "chargeback":
      return "out";
    default:
      return "in";
  }
}

export function calculateMovementNetCents(input: {
  grossCents: MoneyCents;
  discountCents?: MoneyCents;
  increaseCents?: MoneyCents;
  interestCents?: MoneyCents;
  fineCents?: MoneyCents;
  abatementCents?: MoneyCents;
}): MoneyCents {
  const gross = assertSafeMoneyCents(Number(input.grossCents ?? 0));
  const discount = assertSafeMoneyCents(Number(input.discountCents ?? 0));
  const increase = assertSafeMoneyCents(Number(input.increaseCents ?? 0));
  const interest = assertSafeMoneyCents(Number(input.interestCents ?? 0));
  const fine = assertSafeMoneyCents(Number(input.fineCents ?? 0));
  const abatement = assertSafeMoneyCents(Number(input.abatementCents ?? 0));

  const net = gross - discount + increase + interest + fine - abatement;
  return assertSafeMoneyCents(net);
}

export async function listCashSessions(branchId: string): Promise<CashSession[]> {
  const store = await readCashSessionsFile(branchId);
  return Object.values(store.items).sort((a, b) => (a.openedAt < b.openedAt ? 1 : -1));
}

export async function getCashSession(branchId: string, id: string): Promise<CashSession | null> {
  const store = await readCashSessionsFile(branchId);
  return store.items[id] ?? null;
}

export async function listCashMovements(branchId: string, sessionId: string): Promise<CashMovement[]> {
  const store = await readCashMovementsFile(branchId);
  return Object.values(store.items)
    .filter((m) => m.sessionId === sessionId)
    .sort((a, b) => (a.date < b.date ? 1 : -1));
}

export async function computeCashSessionTotals(branchId: string, sessionId: string): Promise<CashSessionTotals> {
  const movements = await listCashMovements(branchId, sessionId);

  const byMethod: Partial<Record<PaymentMethod, MoneyCents>> = {};
  let grossIn = 0;
  let grossOut = 0;

  for (const m of movements) {
    if (m.status === "void") continue;

    const dir = cashMovementDirection(m.type);
    const signed = dir === "in" ? m.netCents : -m.netCents;
    byMethod[m.paymentMethod] = assertSafeMoneyCents(Number(byMethod[m.paymentMethod] ?? 0) + signed);

    if (dir === "in") grossIn += m.netCents;
    else grossOut += m.netCents;
  }

  return {
    byMethodCents: byMethod,
    grossInCents: assertSafeMoneyCents(grossIn),
    grossOutCents: assertSafeMoneyCents(grossOut),
    netCents: assertSafeMoneyCents(grossIn - grossOut)
  };
}

export async function openCashSession(payload: {
  branchId: string;
  cashId: string;
  cashLabel?: string;
  operatorUserId: string;
  operatorName: string;
  openedByUserId: string;
  openedBy: string;
  shift?: string;
  openingNote?: string;
  initialByMethodCents?: Partial<Record<PaymentMethod, MoneyCents>>;
}): Promise<CashSession> {
  const store = await readCashSessionsFile(payload.branchId);
  const id = randomUUID();

  const session: CashSession = {
    id,
    version: 1,
    branchId: payload.branchId,
    cashId: payload.cashId,
    cashLabel: payload.cashLabel,
    operatorUserId: payload.operatorUserId,
    operatorName: payload.operatorName,
    status: "open",
    openedAt: nowIso(),
    openedBy: payload.openedBy,
    openedByUserId: payload.openedByUserId,
    openingNote: payload.openingNote,
    shift: payload.shift,
    initialByMethodCents: payload.initialByMethodCents ?? {},
    audit: [
      createFinanceAuditEntry({
        action: "CASH_OPEN",
        userId: payload.openedByUserId,
        userName: payload.openedBy,
        note: payload.openingNote
      })
    ]
  };

  store.items[id] = session;
  await writeCashSessionsFile(payload.branchId, store);
  return session;
}

export async function patchCashSession(branchId: string, id: string, expectedVersion: number, patch: Partial<CashSession>, audit: FinanceAuditEntry) {
  const store = await readCashSessionsFile(branchId);
  const current = store.items[id];
  if (!current) throw new Error("NotFound");
  if (current.version !== expectedVersion) return { conflict: true as const, current };

  const next: CashSession = {
    ...current,
    ...patch,
    version: current.version + 1,
    audit: [...current.audit, audit]
  };

  store.items[id] = next;
  await writeCashSessionsFile(branchId, store);
  return { conflict: false as const, session: next };
}

export async function addCashMovement(payload: {
  branchId: string;
  sessionId: string;
  createdByUserId: string;
  createdBy: string;
  origin: FinanceOrigin;
  type: CashMovementType;
  paymentMethod: PaymentMethod;
  grossCents: MoneyCents;
  discountCents?: MoneyCents;
  increaseCents?: MoneyCents;
  interestCents?: MoneyCents;
  fineCents?: MoneyCents;
  abatementCents?: MoneyCents;
  note?: string;
  reference?: CashMovement["reference"];
  status?: FinanceEntityStatus;
}): Promise<CashMovement> {
  const store = await readCashMovementsFile(payload.branchId);
  const id = randomUUID();

  const netCents = calculateMovementNetCents({
    grossCents: payload.grossCents,
    discountCents: payload.discountCents,
    increaseCents: payload.increaseCents,
    interestCents: payload.interestCents,
    fineCents: payload.fineCents,
    abatementCents: payload.abatementCents
  });

  const movement: CashMovement = {
    id,
    sessionId: payload.sessionId,
    branchId: payload.branchId,
    date: nowIso(),
    createdBy: payload.createdBy,
    createdByUserId: payload.createdByUserId,
    origin: payload.origin,
    type: payload.type,
    paymentMethod: payload.paymentMethod,
    grossCents: assertSafeMoneyCents(Number(payload.grossCents ?? 0)),
    discountCents: assertSafeMoneyCents(Number(payload.discountCents ?? 0)),
    increaseCents: assertSafeMoneyCents(Number(payload.increaseCents ?? 0)),
    interestCents: assertSafeMoneyCents(Number(payload.interestCents ?? 0)),
    fineCents: assertSafeMoneyCents(Number(payload.fineCents ?? 0)),
    abatementCents: assertSafeMoneyCents(Number(payload.abatementCents ?? 0)),
    netCents,
    note: payload.note,
    reference: payload.reference,
    status: payload.status ?? "active",
    audit: [
      createFinanceAuditEntry({
        action: "CASH_MOVEMENT_CREATE",
        userId: payload.createdByUserId,
        userName: payload.createdBy,
        note: payload.note
      })
    ]
  };

  store.items[id] = movement;
  await writeCashMovementsFile(payload.branchId, store);
  return movement;
}

export function sumByMethodCents(byMethod: Partial<Record<PaymentMethod, MoneyCents>>): MoneyCents {
  return sumCents(Object.values(byMethod ?? {}));
}
