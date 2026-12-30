import { Platform, Share } from "react-native";
import * as Linking from "expo-linking";
import * as WebBrowser from "expo-web-browser";
import { File as LocalFile, Paths, UploadType } from "expo-file-system";
import type { InsuranceDocumentLink } from "@shared/types/family";

export interface PickedDocument {
  name: string;
  contentType: string;
  sizeBytes: number;
  uri: string;
  /** Web only. */
  webFile?: File;
}

/** Puts the file at a signed upload URL. Web: documentFiles.web.ts. */
export async function uploadDocument(uploadUrl: string, document: PickedDocument): Promise<void> {
  const file = new LocalFile(document.uri);
  try {
    const { status } = await file.upload(uploadUrl, {
      httpMethod: "PUT",
      uploadType: UploadType.BINARY_CONTENT,
      headers: { "Content-Type": document.contentType },
      sessionType: "foreground",
    });
    if (status < 200 || status >= 300) throw new Error(`Upload failed with status ${status}`);
  } finally {
    // The picker's copy in the cache, not the user's own file.
    if (file.exists) file.delete();
  }
}

/** Shows the document in the in-app browser. */
export async function openDocument(getLink: () => Promise<InsuranceDocumentLink>): Promise<void> {
  const { url } = await getLink();
  await WebBrowser.openBrowserAsync(url);
}

/**
 * Lets the user keep a copy. iOS: the share sheet, with "Save to Files" and the like (Safari would only
 * show the file). Android: the browser, which saves it to Downloads.
 */
export async function downloadDocument(
  getLink: () => Promise<InsuranceDocumentLink>,
  fileName: string,
): Promise<void> {
  const { url, downloadUrl } = await getLink();
  if (Platform.OS !== "ios") {
    await Linking.openURL(downloadUrl);
    return;
  }

  const file = new LocalFile(Paths.cache, fileName.replace(/[/:]/g, "-"));
  try {
    await LocalFile.downloadFileAsync(url, file, { idempotent: true });
    await Share.share({ url: file.uri });
  } finally {
    if (file.exists) file.delete();
  }
}
