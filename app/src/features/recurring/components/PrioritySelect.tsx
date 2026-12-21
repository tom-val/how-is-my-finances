import { useTranslation } from "react-i18next";
import { Select } from "@/components/ui/select";
import type { ExpensePriority } from "@shared/types/recurringExpense";

/** In display order. */
export const PRIORITIES: ExpensePriority[] = ["essential", "nice_to_have", "savings"];

interface PrioritySelectProps {
  value: ExpensePriority | null;
  onChange: (value: ExpensePriority | null) => void;
  /** Offer "Unassigned". Leave it out once a priority is saved: the API can change it, not clear it. */
  allowUnassigned?: boolean;
  /** Name of the item, for screen readers where several selects are on screen. */
  itemName?: string;
  disabled?: boolean;
  className?: string;
}

export function PrioritySelect({
  value,
  onChange,
  allowUnassigned,
  itemName,
  disabled,
  className,
}: PrioritySelectProps) {
  const { t } = useTranslation();
  const options = PRIORITIES.map((priority) => ({
    value: priority as string,
    label: t(`recurring.priorities.${priority}`),
  }));
  if (allowUnassigned) options.unshift({ value: "", label: t("recurring.priorities.unassigned") });

  return (
    <Select
      value={value ?? ""}
      onValueChange={(next) => onChange(PRIORITIES.find((priority) => priority === next) ?? null)}
      options={options}
      placeholder={t("recurring.priority")}
      accessibilityLabel={[
        itemName,
        t("recurring.priority"),
        t(`recurring.priorities.${value ?? "unassigned"}`),
      ]
        .filter(Boolean)
        .join(", ")}
      disabled={disabled}
      className={className}
    />
  );
}
