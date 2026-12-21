import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { ChevronDown, ChevronUp } from "lucide-react-native";
import { Button } from "@/components/ui/button";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import { formatMoney } from "@/features/insights/components/chartUtils";
import type { FamilyRecurringExpense } from "@shared/types/family";
import { useSetShownInFamily } from "../hooks/useFamily";

function HiddenRow({ item, currency }: { item: FamilyRecurringExpense; currency: string }) {
  const { t } = useTranslation();
  const setShown = useSetShownInFamily();
  return (
    <View className="flex-row items-center gap-3 border-t border-border py-2">
      <Text numberOfLines={2} className="flex-1 text-sm">
        {item.itemName}
      </Text>
      <Text className="text-sm text-muted-foreground">{formatMoney(item.amount, currency)}</Text>
      <Button
        size="sm"
        variant="outline"
        loading={setShown.isPending}
        aria-label={`${t("family.show")}: ${item.itemName}`}
        onPress={() =>
          setShown.mutate(
            { id: item.id, shown: true },
            { onError: () => toast.error(t("family.visibilityFailed")) },
          )
        }
      >
        {t("family.show")}
      </Button>
    </View>
  );
}

interface HiddenRecurringListProps {
  items: FamilyRecurringExpense[];
  currency: string;
}

/** The user's own recurring expenses they keep out of this section, so that they can bring them back. */
export function HiddenRecurringList({ items, currency }: HiddenRecurringListProps) {
  const { t } = useTranslation();
  const [isOpen, setIsOpen] = useState(false);

  return (
    <View className="border-t border-border pt-2">
      <Button
        variant="ghost"
        size="sm"
        className="self-start px-0"
        onPress={() => setIsOpen(!isOpen)}
        aria-expanded={isOpen}
      >
        <Text className="text-sm text-muted-foreground">
          {t("family.hidden", { count: items.length })}
        </Text>
        <Icon as={isOpen ? ChevronUp : ChevronDown} size={16} />
      </Button>
      {isOpen && (
        <>
          <Text className="pb-2 text-xs text-muted-foreground">{t("family.hiddenHint")}</Text>
          {items.map((item) => (
            <HiddenRow key={item.id} item={item} currency={currency} />
          ))}
        </>
      )}
    </View>
  );
}
