import { useCallback } from "react";
import { useFocusEffect } from "expo-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/api/client";
import {
  FAMILY_KEY,
  completeInsuranceDocument,
  createFamilyInvite,
  createFamilyRecurringItem,
  createInsuranceDocument,
  createInsurancePolicy,
  createSavingsEntry,
  deleteFamilyRecurringItem,
  deleteInsuranceDocument,
  deleteInsurancePolicy,
  deleteSavingsEntry,
  getFamilyOverview,
  joinFamily,
  leaveFamily,
  updateFamilyExpensePriority,
  updateFamilyRecurringItem,
  updateInsurancePolicy,
  updateSavingsEntry,
} from "@/api/family";
import { updateRecurringExpense } from "@/api/recurringExpenses";
import type {
  SaveFamilyRecurringItemRequest,
  SaveInsurancePolicyRequest,
  SaveSavingsEntryRequest,
} from "@shared/types/family";
import type { ExpensePriority } from "@shared/types/recurringExpense";
import { uploadDocument, type PickedDocument } from "../documentFiles";

/**
 * The family overview. Another person changes this data too, so it goes stale quickly and is
 * refetched when the tab (which stays mounted) comes back into focus.
 */
export function useFamilyOverview() {
  const queryClient = useQueryClient();
  useFocusEffect(
    useCallback(() => {
      void queryClient.refetchQueries({ queryKey: FAMILY_KEY, type: "active", stale: true });
    }, [queryClient]),
  );
  return useQuery({
    queryKey: FAMILY_KEY,
    queryFn: getFamilyOverview,
    staleTime: 30 * 1000,
  });
}

/** Stays pending until the overview has been refetched, so the row keeps showing the new choice. */
export function useUpdateFamilyPriority() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, priority }: { id: string; priority: ExpensePriority }) =>
      updateFamilyExpensePriority(id, priority),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ["recurringExpenses"] });
      return queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Shows or hides one of the user's own recurring expenses. Pending until the overview is refetched. */
export function useSetShownInFamily() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, shown }: { id: string; shown: boolean }) =>
      updateRecurringExpense(id, { showInFamily: shown }),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ["recurringExpenses"] });
      return queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Creates a custom item, or replaces the one with `id`. */
export function useSaveFamilyRecurringItem() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, request }: { id?: string; request: SaveFamilyRecurringItemRequest }) =>
      id ? updateFamilyRecurringItem(id, request) : createFamilyRecurringItem(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

export function useDeleteFamilyRecurringItem() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteFamilyRecurringItem(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

export function useCreateFamilyInvite() {
  return useMutation({ mutationFn: createFamilyInvite });
}

export function useJoinFamily() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (code: string) => joinFamily({ code }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: FAMILY_KEY }),
  });
}

export function useLeaveFamily() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      try {
        await leaveFamily();
      } catch (err) {
        // Not in a family any more (e.g. left on another device): that is what was asked for.
        if (!(err instanceof ApiError && err.status === 404)) throw err;
      }
    },
    // Reset rather than invalidate: the other member's data must not stay on screen, even if the
    // refetch fails.
    onSuccess: () => {
      void queryClient.resetQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Creates an entry, or replaces the one with `id`. */
export function useSaveSavingsEntry() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, request }: { id?: string; request: SaveSavingsEntryRequest }) =>
      id ? updateSavingsEntry(id, request) : createSavingsEntry(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

export function useDeleteSavingsEntry() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteSavingsEntry(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Creates a policy, or replaces the one with `id`. */
export function useSaveInsurancePolicy() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, request }: { id?: string; request: SaveInsurancePolicyRequest }) =>
      id ? updateInsurancePolicy(id, request) : createInsurancePolicy(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Its documents go with it. */
export function useDeleteInsurancePolicy() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteInsurancePolicy(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}

/** Uploads a picked file to a policy. Pending until the overview lists it. */
export function useAttachInsuranceDocument() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ policyId, file }: { policyId: string; file: PickedDocument }) => {
      const { id, uploadUrl } = await createInsuranceDocument(policyId, {
        fileName: file.name,
        contentType: file.contentType,
        sizeBytes: file.sizeBytes,
      });
      try {
        await uploadDocument(uploadUrl, file);
        await completeInsuranceDocument(id);
      } catch (err) {
        // Otherwise the failed attempt counts towards the policy's limit until the API clears it.
        await deleteInsuranceDocument(id).catch(() => undefined);
        throw err;
      }
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: FAMILY_KEY }),
  });
}

export function useDeleteInsuranceDocument() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteInsuranceDocument(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: FAMILY_KEY });
    },
  });
}
