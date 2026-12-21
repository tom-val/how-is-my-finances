import type { ReactNode } from "react";
import { View } from "react-native";
import Animated, { FadeInDown } from "react-native-reanimated";
import { Text } from "@/components/ui/text";
import { cn } from "@/lib/utils";

/** Fades a block in, one after the other by `order`. Follows the system's reduced-motion setting. */
export function Reveal({ order, children }: { order: number; children: ReactNode }) {
  return <Animated.View entering={FadeInDown.delay(order * 180).duration(450)}>{children}</Animated.View>;
}

export function SlideHeading({ children }: { children: string }) {
  return (
    <Text role="heading" className="text-xl font-semibold text-white/90">
      {children}
    </Text>
  );
}

/** An amount or a name, sized by its length: web can't shrink text to fit. */
export function BigFigure({ children }: { children: string }) {
  const size = children.length <= 7 ? "text-6xl" : children.length <= 12 ? "text-5xl" : "text-4xl";
  return (
    <Text adjustsFontSizeToFit numberOfLines={2} className={cn("font-extrabold leading-tight", size)}>
      {children}
    </Text>
  );
}

/** The AI's text. Renders nothing when there is none, so every slide also works without it. */
export function Comment({ children, order }: { children: string | null | undefined; order: number }) {
  if (!children) return null;
  return (
    <Reveal order={order}>
      <Text className="text-lg leading-7">{children}</Text>
    </Reveal>
  );
}

export function StatRow({ label, value }: { label: string; value: string }) {
  return (
    <View className="flex-row items-baseline justify-between gap-4 border-t border-white/25 py-3">
      <Text className="flex-1 text-base text-white/85">{label}</Text>
      <Text className="text-base font-semibold">{value}</Text>
    </View>
  );
}

export function Bar({ percent, className }: { percent: number; className?: string }) {
  return (
    <View className="h-3 overflow-hidden rounded-full bg-white/20">
      <View className={cn("h-full rounded-full bg-white", className)} style={{ width: `${percent}%` }} />
    </View>
  );
}
