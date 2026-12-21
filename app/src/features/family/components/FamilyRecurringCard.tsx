import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { router } from "expo-router";
import { Button } from "@/components/ui/button";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import { formatMoney } from "@/features/insights/components/chartUtils";
import { PRIORITIES, PrioritySelect } from "@/features/recurring/components/PrioritySelect";
import type { FamilyOverview, FamilyRecurringExpense } from "@shared/types/family";
import { useUpdateFamilyPriority } from "../hooks/useFamily";
import { groupByPriority, memberName } from "../lib";
import { FamilyCard } from "./FamilyCard";

interface RecurringRowProps {
  item: FamilyRecurringExpense;
  owner: string;
  currency: string;
}

function RecurringRow({ item, owner, currency }: RecurringRowProps) {
  const { t } = useTranslation();
  const updatePriority = useUpdateFamilyPriority();
  // The row moves to its new group once the overview is refetched; show the choice until then.
  const priority = updatePriority.isPending ? updatePriority.variables.priority : item.priority;

  return (
    <View className="gap-2 border-t border-border py-3">
      <View className="flex-row items-start gap-3">
        <Text numberOfLines={2} className="flex-1 text-sm font-medium">
          {item.itemName}
        </Text>
        <Text className="text-sm font-medium">{formatMoney(item.amount, currency)}</Text>
      </View>
      <View className="flex-row items-center gap-3">
        <Text numberOfLines={2} className="flex-1 text-xs text-muted-foreground">
          {item.categoryName} · {owner}
        </Text>
        <PrioritySelect
          value={priority}
          onChange={(next) => {
            if (!next || next === item.priority) return;
            updatePriority.mutate(
              { id: item.id, priority: next },
              { onError: () => toast.error(t("family.priorityFailed")) },
            );
          }}
          itemName={item.itemName}
          disabled={updatePriority.isPending}
          className="w-40"
        />
      </View>
    </View>
  );
}

interface FamilyRecurringCardProps {
  overview: FamilyOverview;
  currency: string;
}

/** Everyone's active recurring expenses by priority, the ones still to classify first. */
export function FamilyRecurringCard({ overview, currency }: FamilyRecurringCardProps) {
  const { t } = useTranslation();
  const groups = groupByPriority(overview, ["unassigned", ...PRIORITIES]).filter(
    (group) => group.items.length > 0,
  );
  const owners = new Map(overview.members.map((m) => [m.userId, memberName(m, t)]));

  return (
    <FamilyCard title={t("recurring.title")}>
      {groups.length === 0 ? (
        <View className="items-start gap-3">
          <Text className="text-sm text-muted-foreground">{t("family.noRecurring")}</Text>
          <Button variant="outline" size="sm" onPress={() => router.navigate("/recurring")}>
            {t("family.goToRecurring")}
          </Button>
        </View>
      ) : (
        groups.map((group) => (
          <View key={group.key}>
            <View className="flex-row items-center justify-between gap-3 pb-2">
              <Text role="heading" className="flex-1 text-sm text-muted-foreground">
                {t(`recurring.priorities.${group.key}`)}
              </Text>
              <Text className="text-sm text-muted-foreground">
                {formatMoney(group.total, currency)}
              </Text>
            </View>
            {group.items.map((item) => (
              <RecurringRow
                key={item.id}
                item={item}
                owner={owners.get(item.userId) ?? t("family.partner")}
                currency={currency}
              />
            ))}
          </View>
        ))
      )}
    </FamilyCard>
  );
}
