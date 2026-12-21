import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { getAnalytics, getAnalyticsExpenses } from "@/api/analytics";

export function useAnalytics(
  startYear: number,
  startMonth: number,
  endYear: number,
  endMonth: number,
  excludeRecurring: boolean,
) {
  return useQuery({
    queryKey: ["analytics", startYear, startMonth, endYear, endMonth, excludeRecurring],
    queryFn: () => getAnalytics(startYear, startMonth, endYear, endMonth, excludeRecurring),
    // Changing the period or the filter updates the cards in place instead of flashing a spinner.
    placeholderData: keepPreviousData,
  });
}

export function useAnalyticsExpenses(
  startYear: number,
  startMonth: number,
  endYear: number,
  endMonth: number,
  excludeRecurring: boolean,
  categoryId?: string,
  vendor?: string,
) {
  return useQuery({
    queryKey: [
      "analyticsExpenses",
      startYear,
      startMonth,
      endYear,
      endMonth,
      excludeRecurring,
      categoryId,
      vendor,
    ],
    queryFn: () =>
      getAnalyticsExpenses(
        startYear,
        startMonth,
        endYear,
        endMonth,
        excludeRecurring,
        categoryId,
        vendor,
      ),
    enabled: categoryId !== undefined || vendor !== undefined,
  });
}
