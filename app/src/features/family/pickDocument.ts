import * as DocumentPicker from "expo-document-picker";
import type { PickedDocument } from "./documentFiles";

// The API's limits, which the storage bucket enforces too.
const CONTENT_TYPES = ["application/pdf", "image/jpeg", "image/png"];
const MAX_SIZE_BYTES = 10 * 1024 * 1024;
export const MAX_DOCUMENTS_PER_POLICY = 5;
const MAX_FILE_NAME_LENGTH = 200;

const TYPE_BY_EXTENSION: Record<string, string> = {
  pdf: "application/pdf",
  jpg: "image/jpeg",
  jpeg: "image/jpeg",
  png: "image/png",
};

export type PickProblem = "typeNotAllowed" | "tooLarge" | "emptyFile";

/** Some Android file providers give no type, or a generic one; the extension settles it then. */
function contentTypeOf(name: string, mimeType: string | undefined): string | undefined {
  if (mimeType && CONTENT_TYPES.includes(mimeType)) return mimeType;
  return TYPE_BY_EXTENSION[name.split(".").pop()?.toLowerCase() ?? ""];
}

/** Lets the user choose a file. Null when they cancel, a problem when it cannot be attached. */
export async function pickDocument(): Promise<PickedDocument | PickProblem | null> {
  const result = await DocumentPicker.getDocumentAsync({ type: CONTENT_TYPES, base64: false });
  if (result.canceled) return null;

  const asset = result.assets[0];
  const contentType = contentTypeOf(asset.name, asset.mimeType);
  const sizeBytes = asset.size ?? 0;
  if (!contentType) return "typeNotAllowed";
  if (sizeBytes <= 0) return "emptyFile";
  if (sizeBytes > MAX_SIZE_BYTES) return "tooLarge";

  return {
    // Keeps the end, where the extension is.
    name: asset.name.slice(-MAX_FILE_NAME_LENGTH),
    contentType,
    sizeBytes,
    uri: asset.uri,
    webFile: asset.file,
  };
}
