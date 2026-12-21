/** How necessary a recurring expense is; used by the family overview. */
export type ExpensePriority = "essential" | "nice_to_have" | "savings";

export interface RecurringExpense {
  id: string;
  categoryId: string;
  itemName: string;
  amount: number;
  vendor: string | null;
  comment: string | null;
  dayOfMonth: number;
  isActive: boolean;
  isManual: boolean;
  /** Null until classified. */
  priority: ExpensePriority | null;
  /** False keeps it out of the family overview, for the user as well as their partner. */
  showInFamily: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface RecurringExpenseWithCategory extends RecurringExpense {
  categoryName: string;
  categoryIcon: string | null;
}

export interface CreateRecurringExpenseRequest {
  itemName: string;
  amount: number;
  categoryId: string;
  vendor?: string;
  comment?: string;
  dayOfMonth: number;
  isManual?: boolean;
  priority?: ExpensePriority;
  /** Defaults to true when creating. */
  showInFamily?: boolean;
}

export interface UpdateRecurringExpenseRequest {
  itemName?: string;
  amount?: number;
  categoryId?: string;
  vendor?: string;
  comment?: string;
  dayOfMonth?: number;
  isActive?: boolean;
  isManual?: boolean;
  priority?: ExpensePriority;
  showInFamily?: boolean;
}
