import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import type { CategoryTotal } from "@shared/types/analytics";
import { Button } from "@/components/ui/button";
import { Text } from "@/components/ui/text";
import { ChartEmpty, formatMoney, formatShare } from "./chartUtils";
import { RankedBarList } from "./RankedBarList";

interface CategorySpendingChartProps {
  data: CategoryTotal[];
  currency: string;
  onBarClick?: (categoryId: string, categoryName: string) => void;
}

const COLLAPSED_COUNT = 10;

/** Total spent in the period and its categories, largest first: the top 10 until expanded to all. */
export function CategorySpendingChart({ data, currency, onBarClick }: CategorySpendingChartProps) {
  const { t } = useTranslation();
  const [showAll, setShowAll] = useState(false);

  if (data.length === 0) {
    return <ChartEmpty />;
  }

  const total = data.reduce((sum, item) => sum + item.total, 0);
  const chartData = (showAll ? data : data.slice(0, COLLAPSED_COUNT)).map((item) => ({
    key: item.categoryId,
    label: item.categoryName,
    value: item.total,
    share: formatShare(item.total, total),
  }));

  return (
    <View className="gap-3">
      <View className="flex-row flex-wrap items-baseline justify-between gap-x-3">
        <Text className="text-sm text-muted-foreground">{t("insights.totalSpent")}</Text>
        <Text className="text-lg font-semibold">{formatMoney(total, currency)}</Text>
      </View>
      <RankedBarList
        items={chartData}
        currency={currency}
        onItemPress={
          onBarClick
            ? (item) => {
                if (item.key) onBarClick(item.key, item.label);
              }
            : undefined
        }
      />
      {data.length > COLLAPSED_COUNT ? (
        <Button
          variant="outline"
          size="sm"
          onPress={() => setShowAll((previous) => !previous)}
          accessibilityState={{ expanded: showAll }}
        >
          {showAll ? t("insights.showLess") : t("insights.showAll", { total: data.length })}
        </Button>
      ) : null}
    </View>
  );
}
