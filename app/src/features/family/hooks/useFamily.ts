import { useCallback } from "react";
import { useFocusEffect } from "expo-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/api/client";
import {
  FAMILY_KEY,
  createFamilyInvite,
  createFamilyRecurringItem,
  createSavingsEntry,
  deleteFamilyRecurringItem,
  deleteSavingsEntry,
  getFamilyOverview,
  joinFamily,
  leaveFamily,
  updateFamilyExpensePriority,
  updateFamilyRecurringItem,
  updateSavingsEntry,
} from "@/api/family";
import { updateRecurringExpense } from "@/api/recurringExpenses";
import type { SaveFamilyRecurringItemRequest, SaveSavingsEntryRequest } from "@shared/types/family";
import type { ExpensePriority } from "@shared/types/recurringExpense";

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
