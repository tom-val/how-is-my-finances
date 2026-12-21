import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Dialog } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Text } from "@/components/ui/text";
import { MoneyInput } from "@/components/shared/MoneyInput";
import { PrioritySelect } from "@/features/recurring/components/PrioritySelect";
import { parseDecimalInput } from "@/lib/format";
import type { FamilyRecurringExpense } from "@shared/types/family";
import { useSaveFamilyRecurringItem } from "../hooks/useFamily";

// The API's limits.
const MAX_NAME_LENGTH = 100;
const MIN_AMOUNT = 0.01;
const MAX_AMOUNT = 9_999_999_999.99;

interface FamilyRecurringItemDialogProps {
  /** The custom item to edit; a new one is created without it. */
  item?: FamilyRecurringExpense;
  onClose: () => void;
}

/** Create/edit form. Mount it only while open, so that the fields start from the item each time. */
export function FamilyRecurringItemDialog({ item, onClose }: FamilyRecurringItemDialogProps) {
  const { t } = useTranslation();
  const saveItem = useSaveFamilyRecurringItem();
  const [itemName, setItemName] = useState(item?.itemName ?? "");
  const [amount, setAmount] = useState(item?.amount.toString() ?? "");
  const [priority, setPriority] = useState(item?.priority ?? null);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit() {
    setError(null);

    if (!itemName.trim()) {
      setError(t("family.itemNameRequired"));
      return;
    }

    const amountNum = parseDecimalInput(amount);
    if (isNaN(amountNum) || amountNum < MIN_AMOUNT || amountNum > MAX_AMOUNT) {
      setError(t("family.itemAmountInvalid"));
      return;
    }

    try {
      await saveItem.mutateAsync({
        id: item?.id,
        request: { itemName: itemName.trim(), amount: amountNum, priority },
      });
      onClose();
    } catch {
      setError(t("family.itemSaveFailed"));
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={item ? t("family.editItem") : t("family.addItem")}
    >
      <Text className="text-sm text-muted-foreground">{t("family.itemHint")}</Text>
      <View className="gap-2">
        <Label nativeID="familyItemName-label">{t("family.itemName")}</Label>
        <Input
          aria-labelledby="familyItemName-label"
          value={itemName}
          onChangeText={setItemName}
          maxLength={MAX_NAME_LENGTH}
          autoComplete="off"
        />
      </View>
      <View className="gap-2">
        <Label nativeID="familyItemAmount-label">{t("family.amountPerMonth")}</Label>
        <MoneyInput aria-labelledby="familyItemAmount-label" value={amount} onChange={setAmount} />
      </View>
      <View className="gap-2">
        <Label>{t("recurring.priorityOptional")}</Label>
        <PrioritySelect value={priority} onChange={setPriority} allowUnassigned />
      </View>
      {error && <Text className="text-sm text-destructive">{error}</Text>}
      <Button onPress={() => void handleSubmit()} loading={saveItem.isPending}>
        {t("common.save")}
      </Button>
    </Dialog>
  );
}
