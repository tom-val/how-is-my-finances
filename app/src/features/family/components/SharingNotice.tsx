import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Text } from "@/components/ui/text";

/** What linking shares and what it doesn't. Shown before either side commits to it. */
export function SharingNotice() {
  const { t } = useTranslation();
  return (
    <View className="gap-2 rounded-lg border border-border bg-muted/50 p-3">
      <Text className="text-sm font-medium">{t("family.sharedTitle")}</Text>
      <Text className="text-sm">{t("family.sharedVisible")}</Text>
      <Text className="text-sm">{t("family.sharedHidden")}</Text>
      <Text className="text-sm">{t("family.sharedPriority")}</Text>
    </View>
  );
}
