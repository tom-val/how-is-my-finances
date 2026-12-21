export interface YearReviewCategory {
  name: string;
  total: number;
  percent: number;
}

export interface YearReviewCategoryChange {
  name: string;
  monthlyAverage: number;
  previousMonthlyAverage: number;
}

export interface YearReviewPurchase {
  itemName: string;
  vendor: string | null;
  amount: number;
  month: number;
}

/** Every figure in the review. Computed by the backend, never by the AI. */
export interface YearReviewFacts {
  year: number;
  currency: string;
  /** Last day the figures cover: 31 December, or the day they were computed for the current year. */
  throughDate: string;
  monthsCovered: number;
  totalSpent: number;
  purchaseCount: number;
  monthlyAverage: number;
  /** Null without at least three months in both years. */
  previousMonthlyAverage: number | null;
  totalIncome: number;
  /** Share of the income left over; negative when more was spent. Null without income. */
  savedPercent: number | null;
  recurringTotal: number;
  unplannedTotal: number;
  months: { month: number; total: number }[];
  /** Null without at least two finished months. */
  highestMonth: number | null;
  lowestMonth: number | null;
  topCategories: YearReviewCategory[];
  biggestIncrease: YearReviewCategoryChange | null;
  biggestDecrease: YearReviewCategoryChange | null;
  /** The vendor visited most often, recurring payments left out. */
  favouriteVendor: { vendor: string; count: number; total: number } | null;
  biggestPurchases: YearReviewPurchase[];
  /** Day of the week with the most unplanned spending, 1 = Monday. */
  busiestWeekday: number | null;
  /** Days without any unplanned expense. */
  quietDays: number;
}

/** The AI's text. A comment is null when it was missing or quoted a figure that is not in the facts. */
export interface YearReviewNarrative {
  language: "en" | "lt";
  emoji: string | null;
  title: string;
  intro: string | null;
  total: string | null;
  categories: string | null;
  months: string | null;
  vendor: string | null;
  purchases: string | null;
  planned: string | null;
  changes: string | null;
  tips: string[];
  outro: string | null;
}

export interface YearReview {
  /** Years with expenses, newest first. */
  years: number[];
  /** Those the narrative was written for, or the current ones without a narrative. Null without expenses. */
  facts: YearReviewFacts | null;
  narrative: YearReviewNarrative | null;
  /** The figures have changed since the narrative was written. */
  isOutdated: boolean;
  /** Set while a narrative is being written. */
  pendingJobId: string | null;
}

export interface CreateYearReviewRequest {
  language: "en" | "lt";
}

export interface CreateYearReviewResponse {
  jobId: string;
}
