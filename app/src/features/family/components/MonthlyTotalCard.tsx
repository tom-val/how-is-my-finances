import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Text } from "@/components/ui/text";
import { formatMoney } from "@/features/insights/components/chartUtils";
import type { FamilyOverview } from "@shared/types/family";
import { memberName, sumAmounts } from "../lib";
import { FamilyCard } from "./FamilyCard";

interface MonthlyTotalCardProps {
  overview: FamilyOverview;
  currency: string;
}

/** The answer the section exists for: what all active recurring expenses come to per month. */
export function MonthlyTotalCard({ overview, currency }: MonthlyTotalCardProps) {
  const { t } = useTranslation();
  const { members, recurringExpenses } = overview;

  return (
    <FamilyCard title={t("family.monthlyTotal")}>
      <View className="gap-1">
        <Text className="text-3xl font-bold">
          {formatMoney(sumAmounts(recurringExpenses), currency)}
        </Text>
        <Text className="text-sm text-muted-foreground">{t("family.monthlyTotalHint")}</Text>
      </View>
      {members.length > 1 && (
        <View className="gap-2 border-t border-border pt-3">
          {members.map((member) => (
            <View key={member.userId} className="flex-row items-center justify-between gap-3">
              <Text numberOfLines={1} className="flex-1 text-sm text-muted-foreground">
                {memberName(member, t)}
              </Text>
              <Text className="text-sm font-medium">
                {formatMoney(
                  sumAmounts(recurringExpenses.filter((item) => item.userId === member.userId)),
                  currency,
                )}
              </Text>
            </View>
          ))}
        </View>
      )}
    </FamilyCard>
  );
}
