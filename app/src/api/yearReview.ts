import type {
  CreateYearReviewRequest,
  CreateYearReviewResponse,
  YearReview,
} from "@shared/types/yearReview";
import { apiGet, apiPost } from "./client";

export function getYearReview(year: number): Promise<YearReview> {
  return apiGet<YearReview>(`/v1/year-review/${year}`);
}

export function createYearReview(
  year: number,
  request: CreateYearReviewRequest,
): Promise<CreateYearReviewResponse> {
  return apiPost<CreateYearReviewResponse>(`/v1/year-review/${year}`, request);
}
