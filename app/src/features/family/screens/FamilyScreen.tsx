import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Screen } from "@/components/ui/screen";
import { Text } from "@/components/ui/text";
import { LoadingScreen } from "@/components/ui/spinner";
import { useProfile } from "@/features/settings/hooks/useProfile";
import { FamilyLinkCard } from "../components/FamilyLinkCard";
import { FamilyRecurringCard } from "../components/FamilyRecurringCard";
import { InsuranceCard } from "../components/InsuranceCard";
import { MonthlyTotalCard } from "../components/MonthlyTotalCard";
import { PriorityBreakdownCard } from "../components/PriorityBreakdownCard";
import { SavingsCard } from "../components/SavingsCard";
import { useFamilyOverview } from "../hooks/useFamily";

/** Overview of both partners' recurring expenses, savings and insurance. Affects no month and no insight. */
export function FamilyScreen() {
  const { t } = useTranslation();
  const { data: overview, isLoading, refetch } = useFamilyOverview();
  const { data: profile } = useProfile();
  const currency = profile?.preferredCurrency ?? "EUR";

  if (isLoading) {
    return <LoadingScreen />;
  }

  if (!overview) {
    return (
      <Screen onRefresh={refetch}>
        <Text className="text-destructive">{t("common.error")}</Text>
      </Screen>
    );
  }

  return (
    <Screen onRefresh={refetch}>
      <View className="gap-1">
        <Text role="heading" className="text-2xl font-bold">
          {t("family.title")}
        </Text>
        <Text className="text-sm text-muted-foreground">{t("family.description")}</Text>
      </View>
      <MonthlyTotalCard overview={overview} currency={currency} />
      {overview.recurringExpenses.length > 0 && (
        <PriorityBreakdownCard overview={overview} currency={currency} />
      )}
      <FamilyRecurringCard overview={overview} currency={currency} />
      <SavingsCard overview={overview} currency={currency} />
      <InsuranceCard overview={overview} currency={currency} />
      <FamilyLinkCard members={overview.members} />
    </Screen>
  );
}
