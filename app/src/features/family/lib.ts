import type { TFunction } from "i18next";
import type {
  FamilyMember,
  FamilyOverview,
  FamilyRecurringExpense,
  SavingsEntry,
  SavingsKind,
} from "@shared/types/family";
import type { ExpensePriority } from "@shared/types/recurringExpense";

/** "You" for the user, otherwise the display name, or "Partner" when they have not set one. */
export function memberName(member: FamilyMember, t: TFunction): string {
  if (member.isMe) return t("family.you");
  return member.displayName?.trim() || t("family.partner");
}

export function sumAmounts(items: { amount: number | null }[]): number {
  return items.reduce((sum, item) => sum + (item.amount ?? 0), 0);
}

/** "42%", and "<1%" for a share that would otherwise round to nothing. */
export function formatShare(value: number, total: number): string {
  if (total <= 0) return "0%";
  const percent = (value / total) * 100;
  return percent > 0 && percent < 1 ? "<1%" : `${Math.round(percent)}%`;
}

export type PriorityGroupKey = ExpensePriority | "unassigned";

export interface PriorityGroup {
  key: PriorityGroupKey;
  total: number;
  /** Largest first. */
  items: FamilyRecurringExpense[];
}

/** One group per requested priority, in the given order. */
export function groupByPriority(
  overview: FamilyOverview,
  order: PriorityGroupKey[],
): PriorityGroup[] {
  return order.map((key) => {
    const items = overview.recurringExpenses
      .filter((item) => (item.priority ?? "unassigned") === key)
      .sort((a, b) => b.amount - a.amount);
    return { key, total: sumAmounts(items), items };
  });
}

export type SavingsGroupKey = "savings" | "pension" | "children";

/** Pension and children's funds are kept apart: that money is not there to be spent. */
export const SAVINGS_GROUPS: { key: SavingsGroupKey; kinds: SavingsKind[] }[] = [
  { key: "savings", kinds: ["bank_account", "deposit", "investment", "cash", "other"] },
  { key: "pension", kinds: ["pension_second_pillar", "pension_third_pillar"] },
  { key: "children", kinds: ["child_fund"] },
];

export interface SavingsGroup {
  key: SavingsGroupKey;
  total: number;
  entries: SavingsEntry[];
}

/** Only the groups that have entries. */
export function groupSavings(savings: SavingsEntry[]): SavingsGroup[] {
  return SAVINGS_GROUPS.map(({ key, kinds }) => {
    const entries = savings.filter((entry) => kinds.includes(entry.kind));
    return { key, total: sumAmounts(entries), entries };
  }).filter((group) => group.entries.length > 0);
}

export type ExpiryStatus = "valid" | "soon" | "expired";

const EXPIRES_SOON_DAYS = 30;

/** From whole days until the last day of cover, which itself still counts as covered. */
export function expiryStatus(daysLeft: number): ExpiryStatus {
  if (daysLeft < 0) return "expired";
  return daysLeft <= EXPIRES_SOON_DAYS ? "soon" : "valid";
}
