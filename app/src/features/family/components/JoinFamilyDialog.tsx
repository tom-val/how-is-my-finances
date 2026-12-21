import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { ApiError } from "@/api/client";
import { Button } from "@/components/ui/button";
import { Dialog } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import { useJoinFamily } from "../hooks/useFamily";
import { SharingNotice } from "./SharingNotice";

function joinErrorKey(err: unknown): string {
  if (err instanceof ApiError && err.status === 404) return "family.joinInvalidCode";
  if (err instanceof ApiError && err.status === 409) return "family.joinConflict";
  return "family.joinFailed";
}

/** Enter a partner's code, with what joining will share spelled out first. */
export function JoinFamilyDialog({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation();
  const joinFamily = useJoinFamily();
  const [code, setCode] = useState("");
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit() {
    if (joinFamily.isPending) return;
    setError(null);

    // Codes get spaces when they are copied from a message or typed in groups.
    const cleanCode = code.replace(/\s/g, "").toUpperCase();
    if (!cleanCode) {
      setError(t("family.codeRequired"));
      return;
    }

    try {
      await joinFamily.mutateAsync(cleanCode);
      toast.success(t("family.joined"));
      onClose();
    } catch (err) {
      setError(t(joinErrorKey(err)));
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={t("family.joinTitle")}
    >
      <SharingNotice />
      <View className="gap-2">
        <Label nativeID="familyCode-label">{t("family.code")}</Label>
        <Input
          aria-labelledby="familyCode-label"
          value={code}
          onChangeText={setCode}
          autoCapitalize="characters"
          autoCorrect={false}
          autoComplete="off"
          returnKeyType="done"
          onSubmitEditing={() => void handleSubmit()}
        />
      </View>
      {error && <Text className="text-sm text-destructive">{error}</Text>}
      <Button onPress={() => void handleSubmit()} loading={joinFamily.isPending}>
        {t("family.join")}
      </Button>
    </Dialog>
  );
}
