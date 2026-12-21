import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Progress } from "@/components/ui/progress";
import { Text } from "@/components/ui/text";
import { formatMoney } from "@/features/insights/components/chartUtils";
import { PRIORITIES } from "@/features/recurring/components/PrioritySelect";
import type { FamilyOverview } from "@shared/types/family";
import { formatShare, groupByPriority, sumAmounts } from "../lib";
import { FamilyCard } from "./FamilyCard";

interface PriorityBreakdownCardProps {
  overview: FamilyOverview;
  currency: string;
}

/** Amount and share of the monthly total per priority; "Unassigned" only while there is any. */
export function PriorityBreakdownCard({ overview, currency }: PriorityBreakdownCardProps) {
  const { t } = useTranslation();
  const total = sumAmounts(overview.recurringExpenses);
  const groups = groupByPriority(overview, [...PRIORITIES, "unassigned"]).filter(
    (group) => group.key !== "unassigned" || group.items.length > 0,
  );

  return (
    <FamilyCard title={t("family.byPriority")}>
      {groups.map((group) => (
        <View key={group.key} className="gap-1.5">
          <View className="flex-row items-center gap-3">
            <Text numberOfLines={1} className="flex-1 text-sm">
              {t(`recurring.priorities.${group.key}`)}
            </Text>
            <Text className="text-xs text-muted-foreground">{formatShare(group.total, total)}</Text>
            <Text className="text-sm font-medium">{formatMoney(group.total, currency)}</Text>
          </View>
          <Progress
            value={total > 0 ? (group.total / total) * 100 : 0}
            indicatorClassName={group.key === "unassigned" ? "bg-muted-foreground" : undefined}
          />
        </View>
      ))}
    </FamilyCard>
  );
}
