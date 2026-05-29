export type PlanId = "start" | "pro" | "plus";

export type PlanCTA = {
  label: string;
  href: string;
};

export type Plan = {
  id: PlanId;
  name: string;
  priceCents: number;
  priceLabel: string;
  slogan: string;
  description: string;
  badge?: string;
  targetProfile: string;
  highlights: string[];
  benefits?: string[];
  limitations?: string[];
  cta: PlanCTA;
};

export type PlanMatrixValue = {
  planId: PlanId;
  included: boolean;
  note?: string;
};

export type PlanQuickMatrixRow = {
  id: string;
  label: string;
  values: PlanMatrixValue[];
};

export type PlanComparisonTier = {
  planId: PlanId;
  label: string;
  detail: string;
};

export type PlanFeatureGroup = {
  id: string;
  title: string;
  subtitle: string;
  tiers: PlanComparisonTier[];
};

export type PlanFAQItem = {
  id: string;
  question: string;
  answer: string;
};
