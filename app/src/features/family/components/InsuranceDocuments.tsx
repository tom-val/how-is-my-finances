import { useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";
import { Download, FileText, Paperclip, Trash2 } from "lucide-react-native";
import { getInsuranceDocumentLink } from "@/api/family";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/dialog";
import { Icon } from "@/components/ui/icon";
import { Text } from "@/components/ui/text";
import { toast } from "@/components/ui/toast";
import type { InsuranceDocument, InsurancePolicy } from "@shared/types/family";
import { downloadDocument, openDocument } from "../documentFiles";
import { useAttachInsuranceDocument, useDeleteInsuranceDocument } from "../hooks/useFamily";
import { MAX_DOCUMENTS_PER_POLICY, pickDocument } from "../pickDocument";

function DocumentRow({ document, isMine }: { document: InsuranceDocument; isMine: boolean }) {
  const { t } = useTranslation();
  const deleteDocument = useDeleteInsuranceDocument();
  const [isDeleteOpen, setIsDeleteOpen] = useState(false);
  const [isLinking, setIsLinking] = useState(false);

  async function handleLink(show: typeof downloadDocument) {
    setIsLinking(true);
    try {
      await show(() => getInsuranceDocumentLink(document.id), document.fileName);
    } catch {
      toast.error(t("insurance.openFailed"));
    }
    setIsLinking(false);
  }

  return (
    <View className="flex-row items-center gap-1">
      <Button
        variant="link"
        className="h-9 min-w-0 flex-1 justify-start px-0 md:h-8"
        disabled={isLinking}
        onPress={() => void handleLink(openDocument)}
        aria-label={`${t("insurance.openDocument")}: ${document.fileName}`}
      >
        <Icon as={FileText} size={14} />
        <Text numberOfLines={1} className="min-w-0 flex-1">
          {document.fileName}
        </Text>
      </Button>
      <Button
        variant="ghost"
        size="icon"
        className="h-7 w-7 md:h-7 md:w-7"
        hitSlop={6}
        disabled={isLinking}
        onPress={() => void handleLink(downloadDocument)}
        aria-label={`${t("insurance.downloadDocument")}: ${document.fileName}`}
      >
        <Icon as={Download} size={14} />
      </Button>
      {isMine && (
        <>
          <Button
            variant="ghost"
            size="icon"
            className="h-7 w-7 md:h-7 md:w-7"
            textClassName="text-destructive"
            hitSlop={6}
            onPress={() => {
              deleteDocument.reset();
              setIsDeleteOpen(true);
            }}
            aria-label={`${t("insurance.deleteDocument")}: ${document.fileName}`}
          >
            <Icon as={Trash2} size={14} />
          </Button>
          <ConfirmDialog
            open={isDeleteOpen}
            onOpenChange={setIsDeleteOpen}
            title={t("insurance.deleteDocument")}
            description={t("insurance.confirmDeleteDocument")}
            confirmLabel={t("common.delete")}
            cancelLabel={t("common.cancel")}
            onConfirm={() =>
              deleteDocument.mutate(document.id, { onSuccess: () => setIsDeleteOpen(false) })
            }
            destructive
            isPending={deleteDocument.isPending}
          >
            <Text className="text-sm font-medium">{document.fileName}</Text>
            {deleteDocument.isError && (
              <Text className="text-sm text-destructive">{t("insurance.documentDeleteFailed")}</Text>
            )}
          </ConfirmDialog>
        </>
      )}
    </View>
  );
}

interface InsuranceDocumentsProps {
  policy: InsurancePolicy;
  isMine: boolean;
}

/** The files attached to a policy. The whole family can open and download them; only the owner changes them. */
export function InsuranceDocuments({ policy, isMine }: InsuranceDocumentsProps) {
  const { t } = useTranslation();
  const attachDocument = useAttachInsuranceDocument();
  const canAttach = isMine && policy.documents.length < MAX_DOCUMENTS_PER_POLICY;

  async function handleAttach() {
    try {
      const picked = await pickDocument();
      if (picked === null) return;
      if (typeof picked === "string") {
        toast.error(t(`insurance.${picked}`));
        return;
      }
      await attachDocument.mutateAsync({ policyId: policy.id, file: picked });
      toast.success(t("insurance.attached"));
    } catch (err) {
      console.warn("Attaching a document failed:", err);
      toast.error(t("insurance.attachFailed"));
    }
  }

  if (policy.documents.length === 0 && !canAttach) return null;

  return (
    <View>
      {policy.documents.map((document) => (
        <DocumentRow key={document.id} document={document} isMine={isMine} />
      ))}
      {canAttach && (
        <View className="flex-row flex-wrap items-center gap-x-3 gap-y-1 pt-1">
          <Button
            variant="outline"
            size="sm"
            onPress={() => void handleAttach()}
            loading={attachDocument.isPending}
            aria-label={`${t("insurance.attach")}: ${policy.name}`}
          >
            <Icon as={Paperclip} size={14} />
            <Text>{t("insurance.attach")}</Text>
          </Button>
          {policy.documents.length === 0 && (
            <Text className="text-xs text-muted-foreground">{t("insurance.attachHint")}</Text>
          )}
        </View>
      )}
    </View>
  );
}
