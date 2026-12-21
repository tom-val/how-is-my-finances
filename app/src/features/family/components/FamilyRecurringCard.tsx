import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { router } from "expo-router";
import { EyeOff, Pencil, Plus, Trash2, type LucideIcon } from "lucide-react-native";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/dialog";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import { formatMoney } from "@/features/insights/components/chartUtils";
import { PRIORITIES, PrioritySelect } from "@/features/recurring/components/PrioritySelect";
import type { FamilyOverview, FamilyRecurringExpense } from "@shared/types/family";
import {
  useDeleteFamilyRecurringItem,
  useSetShownInFamily,
  useUpdateFamilyPriority,
} from "../hooks/useFamily";
import { groupByPriority, memberName } from "../lib";
import { FamilyCard } from "./FamilyCard";
import { FamilyRecurringItemDialog } from "./FamilyRecurringItemDialog";
import { HiddenRecurringList } from "./HiddenRecurringList";

interface RowActionProps {
  icon: LucideIcon;
  label: string;
  onPress: () => void;
  loading?: boolean;
  destructive?: boolean;
}

function RowAction({ icon, label, onPress, loading, destructive }: RowActionProps) {
  return (
    <Button
      variant="ghost"
      size="icon"
      className="h-7 w-7 md:h-7 md:w-7"
      textClassName={destructive ? "text-destructive" : undefined}
      hitSlop={6}
      onPress={onPress}
      loading={loading}
      aria-label={label}
    >
      <Icon as={icon} size={14} />
    </Button>
  );
}

/** Keeps the user's own recurring expense out of this section; it can be brought back below the list. */
function HideAction({ item }: { item: FamilyRecurringExpense }) {
  const { t } = useTranslation();
  const setShown = useSetShownInFamily();
  return (
    <RowAction
      icon={EyeOff}
      label={`${t("family.hide")}: ${item.itemName}`}
      loading={setShown.isPending}
      onPress={() =>
        setShown.mutate(
          { id: item.id, shown: false },
          {
            onSuccess: () => toast.success(t("family.hiddenDone")),
            onError: () => toast.error(t("family.visibilityFailed")),
          },
        )
      }
    />
  );
}

/** Edit and delete for an item the user added to this section themselves. */
function CustomItemActions({ item, currency }: { item: FamilyRecurringExpense; currency: string }) {
  const { t } = useTranslation();
  const deleteItem = useDeleteFamilyRecurringItem();
  const [openDialog, setOpenDialog] = useState<"edit" | "delete" | null>(null);
  const close = () => setOpenDialog(null);

  return (
    <View className="flex-row items-center gap-1">
      <RowAction
        icon={Pencil}
        label={`${t("family.editItem")}: ${item.itemName}`}
        onPress={() => setOpenDialog("edit")}
      />
      <RowAction
        icon={Trash2}
        destructive
        label={`${t("family.deleteItem")}: ${item.itemName}`}
        onPress={() => {
          deleteItem.reset();
          setOpenDialog("delete");
        }}
      />
      {openDialog === "edit" && <FamilyRecurringItemDialog item={item} onClose={close} />}
      <ConfirmDialog
        open={openDialog === "delete"}
        onOpenChange={(open) => {
          if (!open) close();
        }}
        title={t("family.deleteItem")}
        description={t("family.confirmDeleteItem")}
        confirmLabel={t("common.delete")}
        cancelLabel={t("common.cancel")}
        onConfirm={() => deleteItem.mutate(item.id, { onSuccess: close })}
        destructive
        isPending={deleteItem.isPending}
      >
        <Text className="text-sm font-medium">
          {item.itemName} · {formatMoney(item.amount, currency)}
        </Text>
        {deleteItem.isError && (
          <Text className="text-sm text-destructive">{t("family.itemDeleteFailed")}</Text>
        )}
      </ConfirmDialog>
    </View>
  );
}

interface RecurringRowProps {
  item: FamilyRecurringExpense;
  owner: string;
  isMine: boolean;
  currency: string;
}

function RecurringRow({ item, owner, isMine, currency }: RecurringRowProps) {
  const { t } = useTranslation();
  const updatePriority = useUpdateFamilyPriority();
  // The row moves to its new group once the overview is refetched; show the choice until then.
  const priority = updatePriority.isPending ? updatePriority.variables.priority : item.priority;

  return (
    <View className="gap-2 border-t border-border py-3">
      <View className="flex-row items-center gap-3">
        <Text numberOfLines={2} className="flex-1 text-sm font-medium">
          {item.itemName}
        </Text>
        <Text className="text-sm font-medium">{formatMoney(item.amount, currency)}</Text>
        {isMine &&
          (item.isCustom ? (
            <CustomItemActions item={item} currency={currency} />
          ) : (
            <HideAction item={item} />
          ))}
      </View>
      <View className="flex-row items-center gap-3">
        <Text numberOfLines={2} className="flex-1 text-xs text-muted-foreground">
          {item.isCustom ? t("family.customItem") : item.categoryName} · {owner}
        </Text>
        <PrioritySelect
          value={priority}
          onChange={(next) => {
            if (!next || next === item.priority) return;
            updatePriority.mutate(
              { id: item.id, priority: next },
              { onError: () => toast.error(t("family.priorityFailed")) },
            );
          }}
          itemName={item.itemName}
          disabled={updatePriority.isPending}
          className="w-40"
        />
      </View>
    </View>
  );
}

interface FamilyRecurringCardProps {
  overview: FamilyOverview;
  currency: string;
}

/**
 * Everyone's active recurring expenses and the items added only here, by priority, the ones still to
 * classify first.
 */
export function FamilyRecurringCard({ overview, currency }: FamilyRecurringCardProps) {
  const { t } = useTranslation();
  const [isAdding, setIsAdding] = useState(false);
  const groups = groupByPriority(overview, ["unassigned", ...PRIORITIES]).filter(
    (group) => group.items.length > 0,
  );
  const membersById = new Map(overview.members.map((m) => [m.userId, m]));

  return (
    <FamilyCard
      title={t("recurring.title")}
      action={
        <Button size="sm" variant="outline" onPress={() => setIsAdding(true)}>
          <Icon as={Plus} />
          <Text>{t("family.add")}</Text>
        </Button>
      }
    >
      {groups.length === 0 ? (
        <View className="items-start gap-3">
          <Text className="text-sm text-muted-foreground">{t("family.noRecurring")}</Text>
          <Button variant="outline" size="sm" onPress={() => router.navigate("/recurring")}>
            {t("family.goToRecurring")}
          </Button>
        </View>
      ) : (
        groups.map((group) => (
          <View key={group.key}>
            <View className="flex-row items-center justify-between gap-3 pb-2">
              <Text role="heading" className="flex-1 text-sm text-muted-foreground">
                {t(`recurring.priorities.${group.key}`)}
              </Text>
              <Text className="text-sm text-muted-foreground">
                {formatMoney(group.total, currency)}
              </Text>
            </View>
            {group.items.map((item) => {
              const member = membersById.get(item.userId);
              return (
                <RecurringRow
                  key={item.id}
                  item={item}
                  owner={member ? memberName(member, t) : t("family.partner")}
                  isMine={member?.isMe ?? false}
                  currency={currency}
                />
              );
            })}
          </View>
        ))
      )}
      {overview.hiddenRecurringExpenses.length > 0 && (
        <HiddenRecurringList items={overview.hiddenRecurringExpenses} currency={currency} />
      )}
      {isAdding && <FamilyRecurringItemDialog onClose={() => setIsAdding(false)} />}
    </FamilyCard>
  );
}
