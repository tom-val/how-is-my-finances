import type { InsuranceDocumentLink } from "@shared/types/family";
import type { PickedDocument } from "./documentFiles";

export type { PickedDocument };

/** Puts the file at a signed upload URL. */
export async function uploadDocument(uploadUrl: string, document: PickedDocument): Promise<void> {
  const response = await fetch(uploadUrl, {
    method: "PUT",
    headers: { "Content-Type": document.contentType },
    body: document.webFile,
  });
  if (!response.ok) throw new Error(`Upload failed with status ${response.status}`);
}

/** Opens the document in a new tab. */
export async function openDocument(getLink: () => Promise<InsuranceDocumentLink>): Promise<void> {
  // Opened before the request: browsers block tabs that don't come straight from a click.
  const tab = window.open("", "_blank");
  try {
    const { url } = await getLink();
    if (tab) {
      tab.opener = null;
      tab.location.href = url;
    } else {
      window.location.assign(url);
    }
  } catch (err) {
    tab?.close();
    throw err;
  }
}

/** The response is an attachment that carries the file name, so the page itself stays where it is. */
export async function downloadDocument(getLink: () => Promise<InsuranceDocumentLink>): Promise<void> {
  const { downloadUrl } = await getLink();
  window.location.assign(downloadUrl);
}
