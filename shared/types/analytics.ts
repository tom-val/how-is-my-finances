export interface AnalyticsResponse {
  categoryTotals: CategoryTotal[];
  vendorTotals: VendorTotal[];
  topExpenses: ExpenseSummary[];
  /** One entry per month the user has in the period, oldest first; 0 when nothing matches. */
  monthlyTotals: MonthlyTotal[];
}

export interface MonthlyTotal {
  year: number;
  month: number;
  total: number;
}

export interface ExpenseSummary {
  id: string;
  itemName: string;
  amount: number;
  vendor: string | null;
  categoryName: string;
  expenseDate: string;
}

export interface CategoryTotal {
  categoryId: string;
  categoryName: string;
  total: number;
}

export interface VendorTotal {
  vendor: string;
  total: number;
  count: number;
}
