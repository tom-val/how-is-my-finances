import type {
  FamilyInvite,
  FamilyOverview,
  JoinFamilyRequest,
  SaveSavingsEntryRequest,
  SavingsEntry,
  UpdatePriorityRequest,
} from "@shared/types/family";
import type { ExpensePriority } from "@shared/types/recurringExpense";
import { apiDelete, apiGet, apiPost, apiPut } from "./client";

/** TanStack Query key for the overview; invalidate it after anything that changes what the family sees. */
export const FAMILY_KEY = ["family"] as const;

export function getFamilyOverview(): Promise<FamilyOverview> {
  return apiGet<FamilyOverview>("/v1/family");
}

export function createFamilyInvite(): Promise<FamilyInvite> {
  return apiPost<FamilyInvite>("/v1/family/invite", {});
}

export function joinFamily(request: JoinFamilyRequest): Promise<void> {
  return apiPost<void>("/v1/family/join", request);
}

export function leaveFamily(): Promise<void> {
  return apiDelete("/v1/family/membership");
}

/** Works for any family member's recurring expense, not just the caller's own. */
export function updateFamilyExpensePriority(id: string, priority: ExpensePriority): Promise<void> {
  const request: UpdatePriorityRequest = { priority };
  return apiPut<void>(`/v1/family/recurring-expenses/${id}/priority`, request);
}

export function createSavingsEntry(request: SaveSavingsEntryRequest): Promise<SavingsEntry> {
  return apiPost<SavingsEntry>("/v1/savings", request);
}

export function updateSavingsEntry(id: string, request: SaveSavingsEntryRequest): Promise<SavingsEntry> {
  return apiPut<SavingsEntry>(`/v1/savings/${id}`, request);
}

export function deleteSavingsEntry(id: string): Promise<void> {
  return apiDelete(`/v1/savings/${id}`);
}
