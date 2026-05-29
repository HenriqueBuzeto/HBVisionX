export type FinanceEntityStatus = "active" | "inactive" | "blocked" | "void";

export type FinanceAuditEntry = {
  id: string;
  date: string;
  userId: string;
  userName: string;
  action: string;
  note?: string;
};

export type FinanceOrigin =
  | "manual"
  | "venda"
  | "devolucao"
  | "caixa"
  | "ajuste"
  | "conciliacao"
  | "importacao"
  | "integracao_bancaria"
  | "fiscal"
  | "sistema";

export type PaymentMethod =
  | "dinheiro"
  | "pix"
  | "debito"
  | "credito"
  | "boleto"
  | "transferencia"
  | "outros";

export type MoneyCents = number;

export type CashSessionStatus = "open" | "closed" | "reopened";

export type CashMovementType =
  | "sale_receipt"
  | "manual_receipt"
  | "supply"
  | "withdrawal"
  | "cash_expense"
  | "refund"
  | "chargeback"
  | "adjustment";

export type CashMovement = {
  id: string;
  sessionId: string;
  branchId: string;
  date: string;
  createdBy: string;
  createdByUserId: string;
  origin: FinanceOrigin;
  type: CashMovementType;
  paymentMethod: PaymentMethod;
  grossCents: MoneyCents;
  discountCents: MoneyCents;
  increaseCents: MoneyCents;
  interestCents: MoneyCents;
  fineCents: MoneyCents;
  abatementCents: MoneyCents;
  netCents: MoneyCents;
  note?: string;
  reference?: {
    kind: string;
    id: string;
    document?: string;
  };
  status: FinanceEntityStatus;
  audit: FinanceAuditEntry[];
};

export type CashSession = {
  id: string;
  version: number;
  branchId: string;
  cashId: string;
  cashLabel?: string;
  operatorUserId: string;
  operatorName: string;
  status: CashSessionStatus;
  openedAt: string;
  openedBy: string;
  openedByUserId: string;
  openingNote?: string;
  shift?: string;
  initialByMethodCents: Partial<Record<PaymentMethod, MoneyCents>>;
  closedAt?: string;
  closedBy?: string;
  closedByUserId?: string;
  closingNote?: string;
  expectedByMethodCents?: Partial<Record<PaymentMethod, MoneyCents>>;
  countedByMethodCents?: Partial<Record<PaymentMethod, MoneyCents>>;
  differenceByMethodCents?: Partial<Record<PaymentMethod, MoneyCents>>;
  requiresApproval?: boolean;
  approvalStatus?: "pending" | "approved" | "rejected";
  approvalNote?: string;
  statusNote?: string;
  audit: FinanceAuditEntry[];
};

export type CashSessionTotals = {
  byMethodCents: Partial<Record<PaymentMethod, MoneyCents>>;
  grossInCents: MoneyCents;
  grossOutCents: MoneyCents;
  netCents: MoneyCents;
};
