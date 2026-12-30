import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Pencil, Plus, Trash2 } from "lucide-react-native";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/dialog";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { formatMoney } from "@/features/insights/components/chartUtils";
import type { FamilyOverview, SavingsEntry } from "@shared/types/family";
import { useDeleteSavingsEntry } from "../hooks/useFamily";
import { groupSavings, memberName, sumAmounts } from "../lib";
import { FamilyCard } from "./FamilyCard";
import { SavingsEntryDialog } from "./SavingsEntryDialog";

interface SavingsRowProps {
  entry: SavingsEntry;
  owner: string;
  isMine: boolean;
  currency: string;
  onEdit: () => void;
}

function SavingsRow({ entry, owner, isMine, currency, onEdit }: SavingsRowProps) {
  const { t } = useTranslation();
  const deleteEntry = useDeleteSavingsEntry();
  const [isDeleteOpen, setIsDeleteOpen] = useState(false);

  return (
    <View className="flex-row items-center gap-3 border-t border-border py-3">
      <View className="min-w-0 flex-1 gap-0.5">
        <Text numberOfLines={2} className="text-sm font-medium">
          {entry.institution}
        </Text>
        <Text className="text-xs text-muted-foreground">
          {owner}
        </Text>
        {entry.note ? <Text className="text-xs text-muted-foreground">{entry.note}</Text> : null}
      </View>
      {entry.amount === null ? (
        <Text className="text-xs text-muted-foreground">{t("family.noAmount")}</Text>
      ) : (
        <Text className="text-sm font-medium">{formatMoney(entry.amount, currency)}</Text>
      )}
      {isMine && (
        <View className="flex-row items-center gap-1">
          <Button
            variant="ghost"
            size="icon"
            className="h-7 w-7 md:h-7 md:w-7"
            hitSlop={6}
            onPress={onEdit}
            aria-label={`${t("family.editSavings")}: ${entry.institution}`}
          >
            <Icon as={Pencil} size={14} />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            className="h-7 w-7 md:h-7 md:w-7"
            textClassName="text-destructive"
            hitSlop={6}
            onPress={() => {
              deleteEntry.reset();
              setIsDeleteOpen(true);
            }}
            aria-label={`${t("family.deleteSavings")}: ${entry.institution}`}
          >
            <Icon as={Trash2} size={14} />
          </Button>
          <ConfirmDialog
            open={isDeleteOpen}
            onOpenChange={setIsDeleteOpen}
            title={t("family.deleteSavings")}
            description={t("family.confirmDeleteSavings")}
            confirmLabel={t("common.delete")}
            cancelLabel={t("common.cancel")}
            onConfirm={() => deleteEntry.mutate(entry.id, { onSuccess: () => setIsDeleteOpen(false) })}
            destructive
            isPending={deleteEntry.isPending}
          >
            <Text className="text-sm font-medium">{entry.institution}</Text>
            {deleteEntry.isError && (
              <Text className="text-sm text-destructive">{t("family.savingsDeleteFailed")}</Text>
            )}
          </ConfirmDialog>
        </View>
      )}
    </View>
  );
}

interface SavingsCardProps {
  overview: FamilyOverview;
  currency: string;
}

/** Where the family keeps its savings, grouped by kind with a total for each. Everyone sees every entry; only its owner can change it. */
export function SavingsCard({ overview, currency }: SavingsCardProps) {
  const { t } = useTranslation();
  const [editing, setEditing] = useState<SavingsEntry | "new" | null>(null);
  const { members, savings } = overview;
  const membersById = new Map(members.map((m) => [m.userId, m]));
  const [showZero, setShowZero] = useState(false);
  const groups = groupSavings(savings);
  const zeroCount = groups.filter((group) => group.total === 0).length;
  const shownGroups = showZero ? groups : groups.filter((group) => group.total !== 0);

  return (
    <FamilyCard
      title={t("family.savings")}
      action={
        <Button size="sm" variant="outline" onPress={() => setEditing("new")}>
          <Icon as={Plus} />
          <Text>{t("family.add")}</Text>
        </Button>
      }
    >
      {savings.length === 0 ? (
        <Text className="text-sm text-muted-foreground">{t("family.noSavings")}</Text>
      ) : (
        <>
          {shownGroups.map((group) => (
            <View key={group.kind}>
              <View className="gap-1 pb-3">
                <View className="flex-row items-baseline justify-between gap-3">
                  <Text role="heading" className="min-w-0 flex-1 font-semibold">
                    {t(`family.savingsGroups.${group.kind}`)}
                  </Text>
                  {group.total !== 0 && (
                    <Text className="text-lg font-bold">{formatMoney(group.total, currency)}</Text>
                  )}
                </View>
                {group.total !== 0 && group.entries.some((entry) => entry.amount === null) && (
                  <Text className="text-xs text-muted-foreground">{t("family.savingsTotalHint")}</Text>
                )}
              </View>
              {group.entries.map((entry) => {
                const member = membersById.get(entry.userId);
                return (
                  <SavingsRow
                    key={entry.id}
                    entry={entry}
                    owner={member ? memberName(member, t) : t("family.partner")}
                    isMine={member?.isMe ?? false}
                    currency={currency}
                    onEdit={() => setEditing(entry)}
                  />
                );
              })}
            </View>
          ))}
          {groups.length - zeroCount > 1 && (
            <Text className="text-xs text-muted-foreground">
              {t("family.savingsAllGroups", { amount: formatMoney(sumAmounts(savings), currency) })}
            </Text>
          )}
          {/* Zero totals are left out, but their entries must stay reachable for editing. */}
          {zeroCount > 0 && (
            <Button size="sm" variant="ghost" className="self-start" onPress={() => setShowZero(!showZero)}>
              <Text>
                {showZero ? t("family.hideZeroSavings") : t("family.showZeroSavings", { number: zeroCount })}
              </Text>
            </Button>
          )}
        </>
      )}
      {editing && (
        <SavingsEntryDialog
          entry={editing === "new" ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </FamilyCard>
  );
}
