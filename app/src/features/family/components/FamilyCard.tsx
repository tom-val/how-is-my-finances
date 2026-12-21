import type { ReactNode } from "react";
import { View } from "react-native";
import { Card, CardContent } from "@/components/ui/card";
import { Text } from "@/components/ui/text";

interface FamilyCardProps {
  title: string;
  /** Sits to the right of the title (e.g. an "Add" button). */
  action?: ReactNode;
  children: ReactNode;
}

/** A titled section of the Family screen; the same look as the Insights cards. */
export function FamilyCard({ title, action, children }: FamilyCardProps) {
  return (
    <Card className="gap-0 py-0">
      <CardContent className="gap-4 px-4 py-4 sm:px-6 sm:py-5">
        <View className="flex-row items-center justify-between gap-3">
          <Text role="heading" className="flex-1 text-sm font-semibold">
            {title}
          </Text>
          {action}
        </View>
        {children}
      </CardContent>
    </Card>
  );
}
