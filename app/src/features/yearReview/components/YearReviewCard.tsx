import { Pressable, View } from "react-native";
import { Link } from "expo-router";
import { LinearGradient } from "expo-linear-gradient";
import { ChevronRight } from "lucide-react-native";
import { useTranslation } from "react-i18next";
import { Icon } from "@/components/ui/icon";
import { Text, TextClassContext } from "@/components/ui/text";
import { SLIDE_COLOURS } from "./slideColours";

/** The way in from Insights. */
export function YearReviewCard({ year }: { year: number }) {
  const { t } = useTranslation();
  return (
    <Link href={{ pathname: "/year-review", params: { year } }} asChild>
      <Pressable accessibilityRole="button" className="overflow-hidden rounded-xl active:opacity-90">
        <LinearGradient colors={SLIDE_COLOURS.cover} start={{ x: 0, y: 0 }} end={{ x: 1, y: 1 }}>
          <TextClassContext.Provider value="text-white">
            <View className="flex-row items-center gap-3 px-4 py-4 sm:px-6">
              <Text className="text-3xl">🎁</Text>
              <View className="min-w-0 flex-1">
                <Text className="text-lg font-bold">{t("yearReview.title", { year })}</Text>
                <Text className="text-sm text-white/85">{t("yearReview.cardDescription")}</Text>
              </View>
              <Icon as={ChevronRight} size={20} />
            </View>
          </TextClassContext.Provider>
        </LinearGradient>
      </Pressable>
    </Link>
  );
}
