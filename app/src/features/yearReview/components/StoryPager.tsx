import { useCallback, useEffect, useEffectEvent, useRef, useState, type ComponentRef, type ReactNode } from "react";
import {
  Dimensions,
  Platform,
  Pressable,
  ScrollView,
  View,
  type LayoutChangeEvent,
  type NativeScrollEvent,
  type NativeSyntheticEvent,
} from "react-native";
import { LinearGradient } from "expo-linear-gradient";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { ChevronLeft, ChevronRight, X } from "lucide-react-native";
import { useTranslation } from "react-i18next";
import { Icon } from "@/components/ui/icon";
import { Text, TextClassContext } from "@/components/ui/text";
import { cn } from "@/lib/utils";
import { SLIDE_COLOURS, type SlideKey } from "./slideColours";

export interface Slide {
  key: SlideKey;
  content: ReactNode;
}

interface StoryPagerProps {
  slides: Slide[];
  onClose: () => void;
}

/** Full-screen slides: swipe, use the buttons, or the arrow keys on web. */
export function StoryPager({ slides, onClose }: StoryPagerProps) {
  const { t } = useTranslation();
  const insets = useSafeAreaInsets();
  const scrollRef = useRef<ComponentRef<typeof ScrollView>>(null);
  const [{ width, height }, setSize] = useState(() => {
    // A good first guess, so that nothing flashes before the layout is known.
    const window = Dimensions.get("window");
    return { width: window.width, height: window.height };
  });
  const [index, setIndex] = useState(0);
  // A slide's content appears (animated) when it is first reached.
  const [furthest, setFurthest] = useState(0);
  // True from a width change until the current slide is back in view; scroll positions are off then.
  const isResizing = useRef(false);
  const isLast = index === slides.length - 1;

  const goTo = useCallback(
    (target: number) => {
      if (target < 0 || target >= slides.length) return;
      // Shown while it scrolls in, not only once it has arrived.
      // Browsers cancel a smooth scroll when that changes the layout, so web jumps instead,
      // without waiting for the scroll event, which can come late.
      setFurthest((current) => Math.max(current, target));
      if (Platform.OS === "web") setIndex(target);
      scrollRef.current?.scrollTo({ x: target * width, animated: Platform.OS !== "web" });
    },
    [slides.length, width],
  );

  useEffect(() => {
    if (Platform.OS !== "web") return;
    function handleKey(event: KeyboardEvent) {
      if (event.key === "ArrowRight") goTo(index + 1);
      else if (event.key === "ArrowLeft") goTo(index - 1);
      else if (event.key === "Escape") onClose();
    }
    window.addEventListener("keydown", handleKey);
    return () => window.removeEventListener("keydown", handleKey);
  }, [goTo, index, onClose]);

  // Keep the same slide in view when the window or the orientation changes.
  const restoreSlide = useEffectEvent(() => {
    scrollRef.current?.scrollTo({ x: index * width, animated: false });
  });
  useEffect(() => {
    if (width === 0) return;
    restoreSlide();
    const frame = requestAnimationFrame(() => {
      isResizing.current = false;
    });
    return () => cancelAnimationFrame(frame);
  }, [width]);

  function handleLayout(event: LayoutChangeEvent) {
    const { width: nextWidth, height: nextHeight } = event.nativeEvent.layout;
    if (nextWidth !== width) isResizing.current = true;
    setSize({ width: nextWidth, height: nextHeight });
  }

  function handleScroll(event: NativeSyntheticEvent<NativeScrollEvent>) {
    if (width === 0 || isResizing.current) return;
    const next = Math.min(slides.length - 1, Math.max(0, Math.round(event.nativeEvent.contentOffset.x / width)));
    if (next !== index) setIndex(next);
    if (next > furthest) setFurthest(next);
  }

  return (
    <TextClassContext.Provider value="text-white">
      <View className="flex-1 bg-black" onLayout={handleLayout}>
        <ScrollView
          ref={scrollRef}
          horizontal
          pagingEnabled
          showsHorizontalScrollIndicator={false}
          scrollEventThrottle={16}
          onScroll={handleScroll}
          className="flex-1"
        >
          {width > 0 &&
            slides.map((slide, i) => (
              <LinearGradient key={slide.key} colors={SLIDE_COLOURS[slide.key]} style={{ width, height }}>
                <ScrollView
                  aria-hidden={i !== index}
                  importantForAccessibility={i === index ? "auto" : "no-hide-descendants"}
                  accessibilityElementsHidden={i !== index}
                  showsVerticalScrollIndicator={false}
                  // Ends above the buttons, so that long slides never run behind them.
                  style={{ marginTop: insets.top + 64, marginBottom: insets.bottom + 80 }}
                  contentContainerStyle={{ flexGrow: 1, justifyContent: "center", paddingVertical: 12 }}
                >
                  <View className="mx-auto w-full max-w-lg gap-6 px-6">
                    {i <= furthest ? slide.content : null}
                  </View>
                </ScrollView>
              </LinearGradient>
            ))}
        </ScrollView>

        <View
          className="absolute inset-x-0 top-0 mx-auto w-full max-w-lg gap-3 px-4"
          style={{ paddingTop: insets.top + 12 }}
        >
          <View className="flex-row gap-1" accessibilityElementsHidden aria-hidden>
            {slides.map((slide, i) => (
              <View
                key={slide.key}
                className={cn("h-1 flex-1 rounded-full", i <= index ? "bg-white" : "bg-white/30")}
              />
            ))}
          </View>
          <Pressable
            onPress={onClose}
            accessibilityRole="button"
            accessibilityLabel={t("yearReview.close")}
            hitSlop={8}
            className="h-10 w-10 items-center justify-center self-end rounded-full active:bg-white/20"
          >
            <Icon as={X} size={24} />
          </Pressable>
        </View>

        <View
          className="absolute inset-x-0 bottom-0 mx-auto w-full max-w-lg flex-row items-center justify-between px-4"
          style={{ paddingBottom: insets.bottom + 20 }}
        >
          <Pressable
            onPress={() => goTo(index - 1)}
            disabled={index === 0}
            accessibilityRole="button"
            accessibilityLabel={t("yearReview.previous")}
            className={cn(
              "h-12 w-12 items-center justify-center rounded-full bg-white/15 active:bg-white/30",
              index === 0 && "opacity-0",
            )}
          >
            <Icon as={ChevronLeft} size={24} />
          </Pressable>
          <Pressable
            onPress={() => (isLast ? onClose() : goTo(index + 1))}
            accessibilityRole="button"
            className="h-12 flex-row items-center justify-center gap-1 rounded-full bg-white px-6 active:opacity-80"
          >
            <Text className="text-base font-semibold text-black">
              {isLast ? t("yearReview.finish") : t("yearReview.next")}
            </Text>
            {isLast ? null : <Icon as={ChevronRight} size={20} className="text-black" />}
          </Pressable>
        </View>
      </View>
    </TextClassContext.Provider>
  );
}
