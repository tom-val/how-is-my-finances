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
  | "deposit"
  | "investment"
  | "cash"
  | "other"
  | "pension_second_pillar"
  | "pension_third_pillar"
  | "child_fund";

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

export type InsuranceKind = "car" | "home" | "travel" | "health" | "life" | "other";

/** A file attached to a policy: PDF, JPEG or PNG. */
export interface InsuranceDocument {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
}

/** Informational only: the cost is never counted in months or in the family's monthly total. */
export interface InsurancePolicy {
  id: string;
  /** The member who added it; only they can edit or delete it and its documents. */
  userId: string;
  kind: InsuranceKind;
  /** What is insured, e.g. "Golf, comprehensive". */
  name: string;
  insurer: string;
  policyNumber: string | null;
  /** Last day of cover, `YYYY-MM-DD`. */
  validUntil: string | null;
  yearlyCost: number | null;
  note: string | null;
  documents: InsuranceDocument[];
  updatedAt: string;
}

export interface FamilyOverview {
  /** Always contains the caller, first. Just the caller when they have not linked with anyone. */
  members: FamilyMember[];
  recurringExpenses: FamilyRecurringExpense[];
  /** The caller's own recurring expenses they keep out of the family overview. Nobody else gets these. */
  hiddenRecurringExpenses: FamilyRecurringExpense[];
  savings: SavingsEntry[];
  /** The next one to run out first; those without a date last. */
  insurance: InsurancePolicy[];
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

/** Used for both create and update (full replacement). */
export interface SaveInsurancePolicyRequest {
  kind: InsuranceKind;
  name: string;
  insurer: string;
  policyNumber: string | null;
  validUntil: string | null;
  yearlyCost: number | null;
  note: string | null;
}

export interface CreateInsuranceDocumentRequest {
  fileName: string;
  contentType: string;
  sizeBytes: number;
}

export interface InsuranceDocumentUpload {
  id: string;
  /** Accepts one PUT of the file, without the API's authorisation header. */
  uploadUrl: string;
}

/** Both work without signing in and expire after a few minutes. */
export interface InsuranceDocumentLink {
  url: string;
  /** Serves the file as a download under its original name. */
  downloadUrl: string;
}
