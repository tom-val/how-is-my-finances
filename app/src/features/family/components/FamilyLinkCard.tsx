import { useState } from "react";
import { Platform, Share, View } from "react-native";
import { useTranslation } from "react-i18next";
import { Copy, Share2 } from "lucide-react-native";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/dialog";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import { formatShortDate } from "@/features/bank/lib/format";
import type { FamilyInvite, FamilyMember } from "@shared/types/family";
import { useCreateFamilyInvite, useLeaveFamily } from "../hooks/useFamily";
import { memberName } from "../lib";
import { FamilyCard } from "./FamilyCard";
import { JoinFamilyDialog } from "./JoinFamilyDialog";
import { SharingNotice } from "./SharingNotice";

function InviteCode({ invite }: { invite: FamilyInvite }) {
  const { t, i18n } = useTranslation();
  const isWeb = Platform.OS === "web";
  const expires = formatShortDate(invite.expiresAt, i18n.language);

  // No clipboard module in the native builds: the system share sheet covers sending and copying.
  async function handlePass() {
    try {
      if (isWeb) {
        await navigator.clipboard.writeText(invite.code);
        toast.success(t("family.codeCopied"));
      } else {
        await Share.share({ message: t("family.shareMessage", { code: invite.code, date: expires }) });
      }
    } catch {
      toast.error(t(isWeb ? "family.copyFailed" : "family.shareFailed"));
    }
  }

  return (
    <View className="items-center gap-3 rounded-lg border border-border bg-muted/50 px-3 py-4">
      <Text selectable className="text-center text-2xl font-bold tracking-widest">
        {invite.code}
      </Text>
      <Text className="text-center text-sm text-muted-foreground">
        {t("family.codeExpires", { date: expires })}
      </Text>
      <Button variant="outline" size="sm" onPress={() => void handlePass()}>
        <Icon as={isWeb ? Copy : Share2} />
        <Text>{t(isWeb ? "family.copyCode" : "family.shareCode")}</Text>
      </Button>
      <Text className="text-center text-xs text-muted-foreground">{t("family.codeHint")}</Text>
    </View>
  );
}

/** Not linked yet: hand out a code, or enter one. */
function LinkCard() {
  const { t } = useTranslation();
  const createInvite = useCreateFamilyInvite();
  const [isJoinOpen, setIsJoinOpen] = useState(false);
  const invite = createInvite.data;

  return (
    <FamilyCard title={t("family.linkTitle")}>
      <Text className="text-sm text-muted-foreground">{t("family.linkDescription")}</Text>
      <SharingNotice />
      {invite && <InviteCode invite={invite} />}
      {createInvite.isError && (
        <Text className="text-sm text-destructive">{t("family.inviteFailed")}</Text>
      )}
      <View className="flex-row flex-wrap gap-2">
        <Button
          variant={invite ? "outline" : "default"}
          onPress={() => createInvite.mutate()}
          loading={createInvite.isPending}
        >
          {invite ? t("family.newCode") : t("family.createCode")}
        </Button>
        <Button variant="outline" onPress={() => setIsJoinOpen(true)}>
          {t("family.enterCode")}
        </Button>
      </View>
      {isJoinOpen && <JoinFamilyDialog onClose={() => setIsJoinOpen(false)} />}
    </FamilyCard>
  );
}

function LinkedCard({ members }: { members: FamilyMember[] }) {
  const { t } = useTranslation();
  const leaveFamily = useLeaveFamily();
  const [isLeaveOpen, setIsLeaveOpen] = useState(false);

  return (
    <FamilyCard title={t("family.linkedTitle")}>
      <View className="gap-1">
        {members.map((member) => (
          <Text key={member.userId} className="text-sm">
            {memberName(member, t)}
          </Text>
        ))}
      </View>
      <Text className="text-sm text-muted-foreground">{t("family.linkedDescription")}</Text>
      <Button
        variant="outline"
        className="self-start"
        textClassName="text-destructive"
        onPress={() => {
          leaveFamily.reset();
          setIsLeaveOpen(true);
        }}
      >
        {t("family.leave")}
      </Button>
      <ConfirmDialog
        open={isLeaveOpen}
        onOpenChange={setIsLeaveOpen}
        title={t("family.leaveTitle")}
        description={t("family.leaveDescription")}
        confirmLabel={t("family.leave")}
        cancelLabel={t("common.cancel")}
        onConfirm={() => leaveFamily.mutate()}
        destructive
        isPending={leaveFamily.isPending}
      >
        {leaveFamily.isError && (
          <Text className="text-sm text-destructive">{t("family.leaveFailed")}</Text>
        )}
      </ConfirmDialog>
    </FamilyCard>
  );
}

export function FamilyLinkCard({ members }: { members: FamilyMember[] }) {
  return members.length > 1 ? <LinkedCard members={members} /> : <LinkCard />;
}
