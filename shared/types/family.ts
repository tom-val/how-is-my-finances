import type { ExpensePriority } from "./recurringExpense";

export interface FamilyMember {
  userId: string;
  /** Null when the member has not set a display name. */
  displayName: string | null;
  isMe: boolean;
}

/** An active recurring expense of any family member. */
export interface FamilyRecurringExpense {
  id: string;
  userId: string;
  itemName: string;
  amount: number;
  dayOfMonth: number;
  categoryName: string;
  /** Null until someone in the family classifies it. */
  priority: ExpensePriority | null;
}

export type SavingsKind =
  | "bank_account"
  | "pension_second_pillar"
  | "pension_third_pillar"
  | "investment"
  | "cash"
  | "other";

/** Where money is kept. Informational only: never counted in months or insights. */
export interface SavingsEntry {
  id: string;
  /** The member who added it; only they can edit or delete it. */
  userId: string;
  kind: SavingsKind;
  /** Bank or fund manager, e.g. "Swedbank". */
  institution: string;
  /** Optional: an entry may just record where the money is. */
  amount: number | null;
  note: string | null;
  updatedAt: string;
}

export interface FamilyOverview {
  /** Always contains the caller, first. Just the caller when they have not linked with anyone. */
  members: FamilyMember[];
  recurringExpenses: FamilyRecurringExpense[];
  savings: SavingsEntry[];
}

export interface FamilyInvite {
  code: string;
  expiresAt: string;
}

export interface JoinFamilyRequest {
  code: string;
}

export interface UpdatePriorityRequest {
  priority: ExpensePriority;
}

/** Used for both create and update (full replacement). */
export interface SaveSavingsEntryRequest {
  kind: SavingsKind;
  institution: string;
  amount: number | null;
  note: string | null;
}
