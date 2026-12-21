import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { createYearReview, getYearReview } from "@/api/yearReview";
import { pollAiJob } from "@/features/bank/hooks/pollAiJob";
import type { YearReviewNarrative } from "@shared/types/yearReview";

/**
 * The year's review, and writing its text. A text still being written when the screen opens
 * (started earlier, or on another device) is waited for as well.
 */
export function useYearReview(year: number) {
  const queryClient = useQueryClient();
  const [failed, setFailed] = useState(false);

  const query = useQuery({
    queryKey: ["yearReview", year],
    queryFn: () => getYearReview(year),
  });

  const create = useMutation({
    mutationFn: (language: YearReviewNarrative["language"]) => createYearReview(year, { language }),
  });

  const jobId = create.data?.jobId ?? query.data?.pendingJobId ?? null;
  const [settledJobId, setSettledJobId] = useState<string | null>(null);

  useEffect(() => {
    if (!jobId || jobId === settledJobId) return;
    let cancelled = false;
    void (async () => {
      const outcome = await pollAiJob(jobId);
      if (cancelled) return;
      if (outcome === "completed") {
        await queryClient.invalidateQueries({ queryKey: ["yearReview", year] });
      }
      if (cancelled) return;
      setFailed(outcome !== "completed");
      setSettledJobId(jobId);
    })();
    return () => {
      cancelled = true;
    };
  }, [jobId, settledJobId, queryClient, year]);

  return {
    review: query.data,
    isLoading: query.isLoading,
    refetch: query.refetch,
    isWriting: create.isPending || (jobId !== null && jobId !== settledJobId),
    hasFailed: failed || create.isError,
    write: (language: YearReviewNarrative["language"]) => {
      setFailed(false);
      create.mutate(language);
    },
  };
}
