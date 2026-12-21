import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Text } from "@/components/ui/text";
import { cn } from "@/lib/utils";
import type { YearReviewCategoryChange, YearReviewFacts, YearReviewNarrative } from "@shared/types/yearReview";
import { Bar, BigFigure, Comment, Reveal, SlideHeading, StatRow } from "./slideParts";
import type { Slide } from "./StoryPager";

const MONTH_CHART_HEIGHT = 140;

/** The story: figures from `facts`, comments from `narrative` where there are any. */
export function useSlides(facts: YearReviewFacts, narrative: YearReviewNarrative | null): Slide[] {
  const { t, i18n } = useTranslation();

  // Whole units: "28 231 EUR" (lt) or "28,231 EUR" (en).
  const separator = i18n.language === "lt" ? "\u00a0" : ",";
  const money = (value: number) =>
    `${Math.round(value).toString().replace(/\B(?=(\d{3})+$)/g, separator)}\u00a0${facts.currency}`;
  const percent = (value: number) => `${Math.round(value)}%`;
  const monthName = (month: number) => t(`months.monthNames.${month}`);

  const slides: Slide[] = [
    {
      key: "cover",
      content: (
        <>
          <Reveal order={0}>
            <Text className="text-7xl leading-[84px]">{narrative?.emoji ?? "🎉"}</Text>
          </Reveal>
          <Reveal order={1}>
            <SlideHeading>{t("yearReview.title", { year: facts.year })}</SlideHeading>
          </Reveal>
          <Reveal order={2}>
            <Text className="text-4xl font-extrabold leading-tight">
              {narrative?.title ?? t("yearReview.numbersOnlyTitle")}
            </Text>
          </Reveal>
          <Comment order={3}>{narrative?.intro}</Comment>
          {facts.throughDate.endsWith("-12-31") ? null : (
            <Text className="text-sm text-white/80">
              {t("yearReview.throughDate", { date: facts.throughDate })}
            </Text>
          )}
        </>
      ),
    },
    {
      key: "total",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.total.heading")}</SlideHeading>
            <BigFigure>{money(facts.totalSpent)}</BigFigure>
          </Reveal>
          <Reveal order={1}>
            <StatRow label={t("yearReview.total.monthlyAverage")} value={money(facts.monthlyAverage)} />
            {facts.previousMonthlyAverage !== null && (
              <StatRow
                label={t("yearReview.total.previousAverage", { year: facts.year - 1 })}
                value={money(facts.previousMonthlyAverage)}
              />
            )}
            {facts.savedPercent !== null && (
              <StatRow
                label={t(facts.savedPercent >= 0 ? "yearReview.total.saved" : "yearReview.total.overspent")}
                value={percent(Math.abs(facts.savedPercent))}
              />
            )}
          </Reveal>
          <Comment order={2}>{narrative?.total}</Comment>
        </>
      ),
    },
    {
      key: "categories",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.categories.heading")}</SlideHeading>
          </Reveal>
          {facts.topCategories.map((category, i) => (
            <Reveal key={category.name} order={i + 1}>
              <View className="gap-2">
                <View className="flex-row items-baseline justify-between gap-3">
                  <Text numberOfLines={1} className={cn("flex-1 font-semibold", i === 0 ? "text-2xl" : "text-base")}>
                    {category.name}
                  </Text>
                  <Text className="text-base">
                    {money(category.total)} · {percent(category.percent)}
                  </Text>
                </View>
                <Bar percent={(category.total / facts.topCategories[0].total) * 100} />
              </View>
            </Reveal>
          ))}
          <Comment order={facts.topCategories.length + 1}>{narrative?.categories}</Comment>
        </>
      ),
    },
  ];

  if (facts.highestMonth !== null && facts.lowestMonth !== null) {
    const max = Math.max(...facts.months.map((m) => m.total));
    const totalOf = (month: number) => money(facts.months.find((m) => m.month === month)?.total ?? 0);
    slides.push({
      key: "months",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.months.heading")}</SlideHeading>
            <Text className="text-5xl font-extrabold leading-tight">{monthName(facts.highestMonth)}</Text>
          </Reveal>
          <Reveal order={1}>
            <View
              className="flex-row items-end gap-1.5"
              accessible
              accessibilityLabel={facts.months.map((m) => `${monthName(m.month)}: ${money(m.total)}`).join(", ")}
            >
              {facts.months.map((m) => (
                <View key={m.month} className="flex-1 items-center gap-1">
                  <View
                    className={cn(
                      "w-full rounded-t",
                      m.month === facts.highestMonth ? "bg-white" : "bg-white/40",
                    )}
                    style={{ height: max > 0 ? Math.max(3, (m.total / max) * MONTH_CHART_HEIGHT) : 3 }}
                  />
                  <Text className="text-xs text-white/85">{m.month}</Text>
                </View>
              ))}
            </View>
          </Reveal>
          <Reveal order={2}>
            <StatRow
              label={t("yearReview.months.highest", { month: monthName(facts.highestMonth) })}
              value={totalOf(facts.highestMonth)}
            />
            <StatRow
              label={t("yearReview.months.lowest", { month: monthName(facts.lowestMonth) })}
              value={totalOf(facts.lowestMonth)}
            />
          </Reveal>
          <Comment order={3}>{narrative?.months}</Comment>
        </>
      ),
    });
  }

  if (facts.favouriteVendor) {
    slides.push({
      key: "vendor",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.vendor.heading")}</SlideHeading>
            <BigFigure>{facts.favouriteVendor.vendor}</BigFigure>
            <Text className="text-xl font-semibold">
              {t("yearReview.vendor.visits", { count: facts.favouriteVendor.count })}
            </Text>
          </Reveal>
          <Reveal order={1}>
            <StatRow label={t("yearReview.vendor.spentThere")} value={money(facts.favouriteVendor.total)} />
            {facts.busiestWeekday !== null && (
              <StatRow
                label={t("yearReview.vendor.busiestWeekday")}
                value={t(`yearReview.weekdays.${facts.busiestWeekday}`)}
              />
            )}
            <StatRow label={t("yearReview.vendor.quietDays")} value={String(facts.quietDays)} />
          </Reveal>
          <Comment order={2}>{narrative?.vendor}</Comment>
        </>
      ),
    });
  }

  if (facts.biggestPurchases.length > 0) {
    slides.push({
      key: "purchases",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.purchases.heading")}</SlideHeading>
          </Reveal>
          {facts.biggestPurchases.map((purchase, i) => (
            <Reveal key={i} order={i + 1}>
              <View className="flex-row items-center gap-4 rounded-2xl bg-white/15 p-4">
                <Text className="text-3xl">{["🥇", "🥈", "🥉"][i]}</Text>
                <View className="min-w-0 flex-1">
                  <Text numberOfLines={2} className="text-lg font-semibold">
                    {purchase.itemName}
                  </Text>
                  <Text numberOfLines={1} className="text-sm text-white/85">
                    {[purchase.vendor, monthName(purchase.month)].filter(Boolean).join(" · ")}
                  </Text>
                </View>
                <Text className="text-lg font-semibold">{money(purchase.amount)}</Text>
              </View>
            </Reveal>
          ))}
          <Comment order={facts.biggestPurchases.length + 1}>{narrative?.purchases}</Comment>
        </>
      ),
    });
  }

  if (facts.recurringTotal > 0) {
    const plannedPercent = (facts.recurringTotal / facts.totalSpent) * 100;
    slides.push({
      key: "planned",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.planned.heading")}</SlideHeading>
            <BigFigure>{percent(plannedPercent)}</BigFigure>
            <Text className="text-lg">{t("yearReview.planned.caption")}</Text>
          </Reveal>
          <Reveal order={1}>
            <Bar percent={plannedPercent} />
          </Reveal>
          <Reveal order={2}>
            <StatRow label={t("yearReview.planned.recurring")} value={money(facts.recurringTotal)} />
            <StatRow label={t("yearReview.planned.unplanned")} value={money(facts.unplannedTotal)} />
          </Reveal>
          <Comment order={3}>{narrative?.planned}</Comment>
        </>
      ),
    });
  }

  if (facts.biggestIncrease || facts.biggestDecrease) {
    const change = (item: YearReviewCategoryChange | null, emoji: string, label: string, order: number) =>
      item && (
        <Reveal order={order}>
          <View className="gap-1 rounded-2xl bg-white/15 p-4">
            <Text className="text-sm text-white/85">
              {emoji} {label}
            </Text>
            <Text numberOfLines={2} className="text-2xl font-bold">
              {item.name}
            </Text>
            <Text className="text-base">
              {t("yearReview.changes.perMonth", {
                from: money(item.previousMonthlyAverage),
                to: money(item.monthlyAverage),
              })}
            </Text>
          </View>
        </Reveal>
      );
    slides.push({
      key: "changes",
      content: (
        <>
          <Reveal order={0}>
            <SlideHeading>{t("yearReview.changes.heading", { year: facts.year - 1 })}</SlideHeading>
          </Reveal>
          {change(facts.biggestIncrease, "📈", t("yearReview.changes.increase"), 1)}
          {change(facts.biggestDecrease, "📉", t("yearReview.changes.decrease"), 2)}
          <Comment order={3}>{narrative?.changes}</Comment>
        </>
      ),
    });
  }

  if (narrative && (narrative.tips.length > 0 || narrative.outro)) {
    slides.push({
      key: "finish",
      content: (
        <>
          {narrative.tips.length > 0 && (
            <Reveal order={0}>
              <SlideHeading>{t("yearReview.finishHeading", { year: facts.year + 1 })}</SlideHeading>
            </Reveal>
          )}
          {narrative.tips.map((tip, i) => (
            <Reveal key={i} order={i + 1}>
              <View className="flex-row gap-3 rounded-2xl bg-white/15 p-4">
                <Text className="text-lg font-bold">{i + 1}</Text>
                <Text className="flex-1 text-base leading-6">{tip}</Text>
              </View>
            </Reveal>
          ))}
          <Comment order={narrative.tips.length + 1}>{narrative.outro}</Comment>
          <Text className="text-xs text-white/80">{t("yearReview.aiNote")}</Text>
        </>
      ),
    });
  }

  return slides;
}
