import type { ExpensePriority } from "./recurringExpense";

export interface FamilyMember {
  userId: string;
  /** Null when the member has not set a display name. */
  displayName: string | null;
  isMe: boolean;
}

/** An active recurring expense of any family member, or an item added only to the family overview. */
export interface FamilyRecurringExpense {
  id: string;
  userId: string;
  itemName: string;
  amount: number;
  /** Null for custom items. */
  dayOfMonth: number | null;
  /** Null for custom items. */
  categoryName: string | null;
  /** Null until someone in the family classifies it. */
  priority: ExpensePriority | null;
  /** Exists only in the family overview and never creates an expense; its owner can edit it here. */
  isCustom: boolean;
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
  /** The caller's own recurring expenses they keep out of the family overview. Nobody else gets these. */
  hiddenRecurringExpenses: FamilyRecurringExpense[];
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
export interface SaveFamilyRecurringItemRequest {
  itemName: string;
  amount: number;
  priority: ExpensePriority | null;
}

/** Used for both create and update (full replacement). */
export interface SaveSavingsEntryRequest {
  kind: SavingsKind;
  institution: string;
  amount: number | null;
  note: string | null;
}
