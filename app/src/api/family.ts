import type {
  CreateInsuranceDocumentRequest,
  FamilyInvite,
  FamilyOverview,
  FamilyRecurringExpense,
  InsuranceDocument,
  InsuranceDocumentLink,
  InsuranceDocumentUpload,
  InsurancePolicy,
  JoinFamilyRequest,
  SaveFamilyRecurringItemRequest,
  SaveInsurancePolicyRequest,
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

/** Works for any family member's recurring expense or custom item, not just the caller's own. */
export function updateFamilyExpensePriority(id: string, priority: ExpensePriority): Promise<void> {
  const request: UpdatePriorityRequest = { priority };
  return apiPut<void>(`/v1/family/recurring-expenses/${id}/priority`, request);
}

export function createFamilyRecurringItem(
  request: SaveFamilyRecurringItemRequest,
): Promise<FamilyRecurringExpense> {
  return apiPost<FamilyRecurringExpense>("/v1/family/recurring-items", request);
}

export function updateFamilyRecurringItem(
  id: string,
  request: SaveFamilyRecurringItemRequest,
): Promise<FamilyRecurringExpense> {
  return apiPut<FamilyRecurringExpense>(`/v1/family/recurring-items/${id}`, request);
}

export function deleteFamilyRecurringItem(id: string): Promise<void> {
  return apiDelete(`/v1/family/recurring-items/${id}`);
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

export function createInsurancePolicy(request: SaveInsurancePolicyRequest): Promise<InsurancePolicy> {
  return apiPost<InsurancePolicy>("/v1/insurance", request);
}

export function updateInsurancePolicy(
  id: string,
  request: SaveInsurancePolicyRequest,
): Promise<InsurancePolicy> {
  return apiPut<InsurancePolicy>(`/v1/insurance/${id}`, request);
}

export function deleteInsurancePolicy(id: string): Promise<void> {
  return apiDelete(`/v1/insurance/${id}`);
}

/** Step one of an upload: PUT the file to the returned URL, then complete it. */
export function createInsuranceDocument(
  policyId: string,
  request: CreateInsuranceDocumentRequest,
): Promise<InsuranceDocumentUpload> {
  return apiPost<InsuranceDocumentUpload>(`/v1/insurance/${policyId}/documents`, request);
}

/** Last step of an upload: the document is listed from now on. */
export function completeInsuranceDocument(id: string): Promise<InsuranceDocument> {
  return apiPost<InsuranceDocument>(`/v1/insurance/documents/${id}/complete`, {});
}

/** Works for any family member's document, not just the caller's own. */
export function getInsuranceDocumentLink(id: string): Promise<InsuranceDocumentLink> {
  return apiGet<InsuranceDocumentLink>(`/v1/insurance/documents/${id}/url`);
}

export function deleteInsuranceDocument(id: string): Promise<void> {
  return apiDelete(`/v1/insurance/documents/${id}`);
}
