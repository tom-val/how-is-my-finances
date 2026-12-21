import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Dialog } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select } from "@/components/ui/select";
import { Text } from "@/components/ui/text";
import { MoneyInput } from "@/components/shared/MoneyInput";
import { parseDecimalInput } from "@/lib/format";
import type { SavingsEntry, SavingsKind } from "@shared/types/family";
import { useSaveSavingsEntry } from "../hooks/useFamily";

const KINDS: SavingsKind[] = [
  "bank_account",
  "pension_second_pillar",
  "pension_third_pillar",
  "investment",
  "cash",
  "other",
];

// The API's limits.
const MAX_INSTITUTION_LENGTH = 100;
const MAX_NOTE_LENGTH = 500;
const MAX_AMOUNT = 9_999_999_999.99;

interface SavingsEntryDialogProps {
  /** The entry to edit; a new one is created without it. */
  entry?: SavingsEntry;
  onClose: () => void;
}

/** Create/edit form. Mount it only while open, so that the fields start from the entry each time. */
export function SavingsEntryDialog({ entry, onClose }: SavingsEntryDialogProps) {
  const { t } = useTranslation();
  const saveEntry = useSaveSavingsEntry();
  const [kind, setKind] = useState<SavingsKind>(entry?.kind ?? "bank_account");
  const [institution, setInstitution] = useState(entry?.institution ?? "");
  const [amount, setAmount] = useState(entry?.amount?.toString() ?? "");
  const [note, setNote] = useState(entry?.note ?? "");
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit() {
    setError(null);

    if (!institution.trim()) {
      setError(t("family.institutionRequired"));
      return;
    }

    const amountNum = amount.trim() ? parseDecimalInput(amount) : null;
    if (amountNum !== null && (isNaN(amountNum) || amountNum < 0 || amountNum > MAX_AMOUNT)) {
      setError(t("family.amountInvalid"));
      return;
    }

    try {
      await saveEntry.mutateAsync({
        id: entry?.id,
        request: {
          kind,
          institution: institution.trim(),
          amount: amountNum,
          note: note.trim() || null,
        },
      });
      onClose();
    } catch {
      setError(t("family.savingsSaveFailed"));
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={entry ? t("family.editSavings") : t("family.addSavings")}
    >
      <View className="gap-2">
        <Label>{t("family.kind")}</Label>
        <Select
          value={kind}
          onValueChange={(value) => setKind(value as SavingsKind)}
          options={KINDS.map((value) => ({ value, label: t(`family.kinds.${value}`) }))}
          placeholder={t("family.kind")}
        />
      </View>
      <View className="gap-2">
        <Label nativeID="savingsInstitution-label">{t("family.institution")}</Label>
        <Input
          aria-labelledby="savingsInstitution-label"
          value={institution}
          onChangeText={setInstitution}
          placeholder={t("family.institutionPlaceholder")}
          maxLength={MAX_INSTITUTION_LENGTH}
          autoComplete="off"
        />
      </View>
      <View className="gap-2">
        <Label nativeID="savingsAmount-label">{t("family.amountOptional")}</Label>
        <MoneyInput aria-labelledby="savingsAmount-label" value={amount} onChange={setAmount} />
      </View>
      <View className="gap-2">
        <Label nativeID="savingsNote-label">{t("family.noteOptional")}</Label>
        <Input
          aria-labelledby="savingsNote-label"
          value={note}
          onChangeText={setNote}
          maxLength={MAX_NOTE_LENGTH}
          autoComplete="off"
        />
        <Text className="text-xs text-muted-foreground">{t("family.noteHint")}</Text>
      </View>
      {error && <Text className="text-sm text-destructive">{error}</Text>}
      <Button onPress={() => void handleSubmit()} loading={saveEntry.isPending}>
        {t("common.save")}
      </Button>
    </Dialog>
  );
}
