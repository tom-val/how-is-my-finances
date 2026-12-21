import { useCallback, useState } from "react";
import { ActivityIndicator, Pressable, View } from "react-native";
import { LinearGradient } from "expo-linear-gradient";
import { router, useLocalSearchParams } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { X } from "lucide-react-native";
import { useTranslation } from "react-i18next";
import { Icon } from "@/components/ui/icon";
import { KeyboardAwareScrollView } from "@/components/ui/keyboard-aware-scroll-view";
import { Text, TextClassContext } from "@/components/ui/text";
import { cn } from "@/lib/utils";
import type { YearReviewFacts, YearReviewNarrative } from "@shared/types/yearReview";
import { SLIDE_COLOURS } from "../components/slideColours";
import { StoryPager } from "../components/StoryPager";
import { useSlides } from "../components/useSlides";
import { defaultReviewYear } from "../defaultYear";
import { useYearReview } from "../hooks/useYearReview";

function closeReview() {
  if (router.canGoBack()) router.back();
  else router.replace("/insights");
}

/** Button for the coloured start screen, where the kit's theme colours don't fit. */
function StartButton({ label, onPress, primary }: { label: string; onPress: () => void; primary?: boolean }) {
  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      className={cn(
        "min-h-12 items-center justify-center rounded-full px-6 py-3 active:opacity-80",
        primary ? "bg-white" : "border border-white/50",
      )}
    >
      <Text className={cn("text-center text-base font-semibold", primary && "text-black")}>{label}</Text>
    </Pressable>
  );
}

function Story({
  facts,
  narrative,
  onClose,
}: {
  facts: YearReviewFacts;
  narrative: YearReviewNarrative | null;
  onClose: () => void;
}) {
  return <StoryPager slides={useSlides(facts, narrative)} onClose={onClose} />;
}

/** Full-screen year wrap-up: a start screen, then the story. */
export function YearReviewScreen() {
  const params = useLocalSearchParams<{ year?: string }>();
  const [year, setYear] = useState(() => {
    const requested = Number(params.year);
    return Number.isInteger(requested) && requested > 0 ? requested : defaultReviewYear();
  });

  return (
    <>
      <StatusBar style="light" />
      <TextClassContext.Provider value="text-white">
        <YearReviewYear
          key={year}
          year={year}
          onYearChange={setYear}
        />
      </TextClassContext.Provider>
    </>
  );
}

interface YearReviewYearProps {
  year: number;
  onYearChange: (year: number) => void;
}

function YearReviewYear({ year, onYearChange }: YearReviewYearProps) {
  const { t, i18n } = useTranslation();
  const insets = useSafeAreaInsets();
  const language = i18n.language === "lt" ? "lt" : "en";
  const { review, isLoading, refetch, isWriting, hasFailed, write } = useYearReview(year);
  const [isOpen, setIsOpen] = useState(false);
  const closeStory = useCallback(() => setIsOpen(false), []);

  if (isOpen && review?.facts) {
    return <Story facts={review.facts} narrative={review.narrative} onClose={closeStory} />;
  }

  const narrative = review?.narrative ?? null;
  const canRewrite = narrative !== null && (review?.isOutdated || narrative.language !== language);

  function renderBody() {
    if (isLoading) return <ActivityIndicator color="#ffffff" />;

    if (!review) {
      return (
        <>
          <Text>{t("common.error")}</Text>
          <StartButton primary label={t("yearReview.retry")} onPress={() => void refetch()} />
        </>
      );
    }

    if (!review.facts) return <Text className="text-lg">{t("yearReview.noExpenses", { year })}</Text>;

    if (isWriting) {
      return (
        <View className="gap-4" accessibilityLiveRegion="polite">
          <View className="flex-row items-center gap-3">
            <ActivityIndicator color="#ffffff" />
            <Text className="flex-1 text-lg">{t("yearReview.writing")}</Text>
          </View>
          <StartButton label={t("yearReview.numbersOnly")} onPress={() => setIsOpen(true)} />
        </View>
      );
    }

    return (
      <>
        {hasFailed && <Text className="rounded-xl bg-black/25 p-4">{t("yearReview.failed")}</Text>}
        {narrative ? (
          <>
            {review.isOutdated && <Text className="text-white/85">{t("yearReview.outdated")}</Text>}
            <StartButton primary label={t("yearReview.open")} onPress={() => setIsOpen(true)} />
            {canRewrite && <StartButton label={t("yearReview.rewrite")} onPress={() => write(language)} />}
          </>
        ) : (
          <>
            <Text className="text-lg leading-7">{t("yearReview.description")}</Text>
            <StartButton primary label={t("yearReview.create")} onPress={() => write(language)} />
            <StartButton label={t("yearReview.numbersOnly")} onPress={() => setIsOpen(true)} />
          </>
        )}
        {(!narrative || canRewrite) && (
          <Text className="text-sm leading-5 text-white/85">{t("yearReview.privacy")}</Text>
        )}
      </>
    );
  }

  return (
    <LinearGradient colors={SLIDE_COLOURS.cover} style={{ flex: 1 }}>
      <KeyboardAwareScrollView
        className="flex-1"
        contentContainerStyle={{
          flexGrow: 1,
          justifyContent: "center",
          paddingTop: insets.top + 64,
          paddingBottom: insets.bottom + 32,
        }}
      >
        <View className="mx-auto w-full max-w-lg gap-5 px-6">
          <Text className="text-6xl leading-[72px]">🎁</Text>
          <Text role="heading" className="text-4xl font-extrabold leading-tight">
            {t("yearReview.title", { year })}
          </Text>
          {review && review.years.length > 0 && (review.years.length > 1 || !review.facts) && (
            <View className="flex-row flex-wrap gap-2">
              {review.years.map((option) => (
                <Pressable
                  key={option}
                  onPress={() => onYearChange(option)}
                  accessibilityRole="button"
                  accessibilityState={{ selected: option === year }}
                  className={cn("h-11 justify-center rounded-full px-4", option === year ? "bg-white" : "bg-white/15")}
                >
                  <Text className={cn("text-base font-semibold", option === year && "text-black")}>{option}</Text>
                </Pressable>
              ))}
            </View>
          )}
          {renderBody()}
        </View>
      </KeyboardAwareScrollView>
      <Pressable
        onPress={closeReview}
        accessibilityRole="button"
        accessibilityLabel={t("yearReview.close")}
        hitSlop={8}
        className="absolute right-4 h-10 w-10 items-center justify-center rounded-full active:bg-white/20"
        style={{ top: insets.top + 12 }}
      >
        <Icon as={X} size={24} />
      </Pressable>
    </LinearGradient>
  );
}
