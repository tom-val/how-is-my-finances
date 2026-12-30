import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Pencil, Plus, Trash2 } from "lucide-react-native";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/dialog";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { daysUntil, formatShortDate } from "@/features/bank/lib/format";
import { formatMoney } from "@/features/insights/components/chartUtils";
import { cn } from "@/lib/utils";
import type { FamilyOverview, InsurancePolicy } from "@shared/types/family";
import { useDeleteInsurancePolicy } from "../hooks/useFamily";
import { expiryStatus, memberName, type ExpiryStatus } from "../lib";
import { FamilyCard } from "./FamilyCard";
import { InsuranceDocuments } from "./InsuranceDocuments";
import { InsurancePolicyDialog } from "./InsurancePolicyDialog";

const STATUS_CLASSES: Record<ExpiryStatus, string> = {
  valid: "text-muted-foreground",
  soon: "font-medium text-amber-800 dark:text-amber-300",
  expired: "font-medium text-destructive",
};

function ValidUntil({ date }: { date: string }) {
  const { t, i18n } = useTranslation();
  const status = expiryStatus(daysUntil(date));
  return (
    <Text className={cn("text-xs", STATUS_CLASSES[status])}>
      {t(`insurance.status.${status}`, { date: formatShortDate(date, i18n.language) })}
    </Text>
  );
}

interface PolicyRowProps {
  policy: InsurancePolicy;
  owner: string;
  isMine: boolean;
  currency: string;
  onEdit: () => void;
}

function PolicyRow({ policy, owner, isMine, currency, onEdit }: PolicyRowProps) {
  const { t } = useTranslation();
  const deletePolicy = useDeleteInsurancePolicy();
  const [isDeleteOpen, setIsDeleteOpen] = useState(false);

  return (
    <View className="gap-2 border-t border-border py-3">
      <View className="flex-row items-start gap-3">
        <View className="min-w-0 flex-1 gap-0.5">
          <Text numberOfLines={2} className="text-sm font-medium">
            {policy.name}
          </Text>
          <Text className="text-xs text-muted-foreground">
            {t(`insurance.kinds.${policy.kind}`)} · {policy.insurer} · {owner}
          </Text>
          {policy.validUntil && <ValidUntil date={policy.validUntil} />}
          {policy.policyNumber && (
            <Text selectable className="text-xs text-muted-foreground">
              {t("insurance.policyNumberValue", { number: policy.policyNumber })}
            </Text>
          )}
          {policy.yearlyCost !== null && (
            <Text className="text-xs text-muted-foreground">
              {t("insurance.perYear", { amount: formatMoney(policy.yearlyCost, currency) })}
            </Text>
          )}
          {policy.note && <Text className="text-xs text-muted-foreground">{policy.note}</Text>}
        </View>
        {isMine && (
          <View className="flex-row items-center gap-1">
            <Button
              variant="ghost"
              size="icon"
              className="h-7 w-7 md:h-7 md:w-7"
              hitSlop={6}
              onPress={onEdit}
              aria-label={`${t("insurance.editTitle")}: ${policy.name}`}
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
                deletePolicy.reset();
                setIsDeleteOpen(true);
              }}
              aria-label={`${t("insurance.deleteTitle")}: ${policy.name}`}
            >
              <Icon as={Trash2} size={14} />
            </Button>
            <ConfirmDialog
              open={isDeleteOpen}
              onOpenChange={setIsDeleteOpen}
              title={t("insurance.deleteTitle")}
              description={t("insurance.confirmDelete")}
              confirmLabel={t("common.delete")}
              cancelLabel={t("common.cancel")}
              onConfirm={() => deletePolicy.mutate(policy.id, { onSuccess: () => setIsDeleteOpen(false) })}
              destructive
              isPending={deletePolicy.isPending}
            >
              <Text className="text-sm font-medium">{policy.name}</Text>
              {deletePolicy.isError && (
                <Text className="text-sm text-destructive">{t("insurance.deleteFailed")}</Text>
              )}
            </ConfirmDialog>
          </View>
        )}
      </View>
      <InsuranceDocuments policy={policy} isMine={isMine} />
    </View>
  );
}

interface InsuranceCardProps {
  overview: FamilyOverview;
  currency: string;
}

/** The family's insurance policies and their documents, so that both partners have them at hand. */
export function InsuranceCard({ overview, currency }: InsuranceCardProps) {
  const { t } = useTranslation();
  const [editing, setEditing] = useState<InsurancePolicy | "new" | null>(null);
  const { members, insurance } = overview;
  const membersById = new Map(members.map((m) => [m.userId, m]));

  return (
    <FamilyCard
      title={t("insurance.title")}
      action={
        <Button
          size="sm"
          variant="outline"
          onPress={() => setEditing("new")}
          aria-label={t("insurance.addTitle")}
        >
          <Icon as={Plus} />
          <Text>{t("insurance.add")}</Text>
        </Button>
      }
    >
      {insurance.length === 0 ? (
        <Text className="text-sm text-muted-foreground">{t("insurance.empty")}</Text>
      ) : (
        <View>
          {insurance.map((policy) => {
            const member = membersById.get(policy.userId);
            return (
              <PolicyRow
                key={policy.id}
                policy={policy}
                owner={member ? memberName(member, t) : t("family.partner")}
                isMine={member?.isMe ?? false}
                currency={currency}
                onEdit={() => setEditing(policy)}
              />
            );
          })}
        </View>
      )}
      {editing && (
        <InsurancePolicyDialog
          policy={editing === "new" ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
    </FamilyCard>
  );
}
