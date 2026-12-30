import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { addYears, format } from "date-fns";
import { Button } from "@/components/ui/button";
import { DateInput } from "@/components/ui/date-input";
import { Dialog } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select } from "@/components/ui/select";
import { Text } from "@/components/ui/text";
import { MoneyInput } from "@/components/shared/MoneyInput";
import { parseDecimalInput } from "@/lib/format";
import type { InsuranceKind, InsurancePolicy } from "@shared/types/family";
import { useSaveInsurancePolicy } from "../hooks/useFamily";

const KINDS: InsuranceKind[] = ["car", "home", "travel", "health", "life", "other"];

// The API's limits.
const MAX_NAME_LENGTH = 100;
const MAX_POLICY_NUMBER_LENGTH = 50;
const MAX_NOTE_LENGTH = 500;
const MAX_COST = 9_999_999_999.99;

interface InsurancePolicyDialogProps {
  /** The policy to edit; a new one is created without it. */
  policy?: InsurancePolicy;
  onClose: () => void;
}

/** Create/edit form. Mount it only while open, so that the fields start from the policy each time. */
export function InsurancePolicyDialog({ policy, onClose }: InsurancePolicyDialogProps) {
  const { t } = useTranslation();
  const savePolicy = useSaveInsurancePolicy();
  const [kind, setKind] = useState<InsuranceKind>(policy?.kind ?? "car");
  const [name, setName] = useState(policy?.name ?? "");
  const [insurer, setInsurer] = useState(policy?.insurer ?? "");
  const [policyNumber, setPolicyNumber] = useState(policy?.policyNumber ?? "");
  // The native pickers cannot show "no date", so the field appears only once a date is wanted. Kept apart
  // from the value, which the web input empties while a date is being typed.
  const [hasDate, setHasDate] = useState(policy?.validUntil != null);
  const [validUntil, setValidUntil] = useState(
    () => policy?.validUntil ?? format(addYears(new Date(), 1), "yyyy-MM-dd"),
  );
  const [yearlyCost, setYearlyCost] = useState(policy?.yearlyCost?.toString() ?? "");
  const [note, setNote] = useState(policy?.note ?? "");
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit() {
    setError(null);

    if (!name.trim()) {
      setError(t("insurance.nameRequired"));
      return;
    }
    if (!insurer.trim()) {
      setError(t("insurance.insurerRequired"));
      return;
    }

    const cost = yearlyCost.trim() ? parseDecimalInput(yearlyCost) : null;
    if (cost !== null && (isNaN(cost) || cost < 0 || cost > MAX_COST)) {
      setError(t("family.amountInvalid"));
      return;
    }

    try {
      await savePolicy.mutateAsync({
        id: policy?.id,
        request: {
          kind,
          name: name.trim(),
          insurer: insurer.trim(),
          policyNumber: policyNumber.trim() || null,
          validUntil: (hasDate && validUntil) || null,
          yearlyCost: cost,
          note: note.trim() || null,
        },
      });
      onClose();
    } catch {
      setError(t("insurance.saveFailed"));
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={policy ? t("insurance.editTitle") : t("insurance.addTitle")}
    >
      <View className="gap-2">
        <Label>{t("insurance.kind")}</Label>
        <Select
          value={kind}
          onValueChange={(value) => setKind(value as InsuranceKind)}
          options={KINDS.map((value) => ({ value, label: t(`insurance.kinds.${value}`) }))}
          placeholder={t("insurance.kind")}
        />
      </View>
      <View className="gap-2">
        <Label nativeID="insuranceName-label">{t("insurance.name")}</Label>
        <Input
          aria-labelledby="insuranceName-label"
          value={name}
          onChangeText={setName}
          placeholder={t("insurance.namePlaceholder")}
          maxLength={MAX_NAME_LENGTH}
          autoComplete="off"
        />
      </View>
      <View className="gap-2">
        <Label nativeID="insuranceInsurer-label">{t("insurance.insurer")}</Label>
        <Input
          aria-labelledby="insuranceInsurer-label"
          value={insurer}
          onChangeText={setInsurer}
          placeholder={t("insurance.insurerPlaceholder")}
          maxLength={MAX_NAME_LENGTH}
          autoComplete="off"
        />
      </View>
      <View className="gap-2">
        <Label>{t("insurance.validUntil")}</Label>
        {hasDate ? (
          <View className="flex-row flex-wrap items-center gap-2">
            <View className="min-w-40 flex-1">
              <DateInput
                value={validUntil}
                onChange={setValidUntil}
                accessibilityLabel={t("insurance.validUntil")}
              />
            </View>
            <Button variant="ghost" onPress={() => setHasDate(false)}>
              {t("insurance.removeDate")}
            </Button>
          </View>
        ) : (
          <Button variant="outline" className="self-start" onPress={() => setHasDate(true)}>
            {t("insurance.addDate")}
          </Button>
        )}
      </View>
      <View className="gap-2">
        <Label nativeID="insurancePolicyNumber-label">{t("insurance.policyNumber")}</Label>
        <Input
          aria-labelledby="insurancePolicyNumber-label"
          value={policyNumber}
          onChangeText={setPolicyNumber}
          maxLength={MAX_POLICY_NUMBER_LENGTH}
          autoCapitalize="characters"
          autoCorrect={false}
          autoComplete="off"
        />
      </View>
      <View className="gap-2">
        <Label nativeID="insuranceCost-label">{t("insurance.yearlyCost")}</Label>
        <MoneyInput aria-labelledby="insuranceCost-label" value={yearlyCost} onChange={setYearlyCost} />
        <Text className="text-xs text-muted-foreground">{t("insurance.costHint")}</Text>
      </View>
      <View className="gap-2">
        <Label nativeID="insuranceNote-label">{t("family.noteOptional")}</Label>
        <Input
          aria-labelledby="insuranceNote-label"
          value={note}
          onChangeText={setNote}
          maxLength={MAX_NOTE_LENGTH}
          autoComplete="off"
        />
      </View>
      <View className="gap-1">
        {!policy && <Text className="text-xs text-muted-foreground">{t("insurance.documentsHint")}</Text>}
        <Text className="text-xs text-muted-foreground">{t("insurance.sharedHint")}</Text>
      </View>
      {error && <Text className="text-sm text-destructive">{error}</Text>}
      <Button onPress={() => void handleSubmit()} loading={savePolicy.isPending}>
        {t("common.save")}
      </Button>
    </Dialog>
  );
}
