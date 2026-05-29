import type { CrmEvent, CrmMessage, CrmTask, CrmWalletItem } from "./types";

function daysBetween(fromIso?: string | null, to = new Date()) {
  if (!fromIso) return null;
  const from = new Date(fromIso);
  if (Number.isNaN(from.getTime())) return null;
  const diff = to.getTime() - from.getTime();
  return Math.max(0, Math.floor(diff / (1000 * 60 * 60 * 24)));
}

function stableSeed(input: string) {
  let hash = 0;
  for (let i = 0; i < input.length; i += 1) {
    hash = (hash * 31 + input.charCodeAt(i)) | 0;
  }
  return Math.abs(hash);
}

function isoDaysAgo(days: number) {
  const d = new Date();
  d.setDate(d.getDate() - days);
  return d.toISOString();
}

function isoDaysFromNow(days: number) {
  const d = new Date();
  d.setDate(d.getDate() + days);
  return d.toISOString();
}

export const mockCrmWallet: CrmWalletItem[] = [];

export function getMockCrmWalletItem(customerId: string) {
  return mockCrmWallet.find((i) => i.customerId === customerId) ?? null;
}

export const mockCrmEvents: CrmEvent[] = [];

export const mockCrmTasks: CrmTask[] = [];

export const mockCrmMessages: CrmMessage[] = [];

export function getCrmCustomerTimeline(customerId: string) {
  return { events: [], tasks: [], messages: [], timeline: [] };
}
