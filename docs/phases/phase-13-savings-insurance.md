# Phase 13 — Savings groups + Insurance

Requested on 2026-12-30: keep pension funds (and perhaps children's funds) apart from other savings, add "deposit" as a savings type, and add an insurance section where the policies themselves can be attached. The reason for the last one: only one partner has the car's policy, and the other can't get at it.

## Status: Built 2026-12-30, not yet deployed. Checked on web and in the iOS Simulator with two linked local accounts; not yet on Android

Everything here lives in the Family section and follows its rules (see [phase 11](phase-11-family.md)): an overview only, nothing changes months, expenses or insights. The owner edits, both partners see.

All three parts ship together. The web gets them with the deploy. The phone apps need **new native builds**: the document picker is a native module, so the app version went from 1.1.0 to 1.2.0 and OTA updates no longer reach 1.1.0 builds.

## Decisions
1. **Savings totals**: every savings type is kept apart, with its own total. The combined figure is in small print.
2. **Children's funds**: one savings type, with the child's name in the note.
3. **Insurance visibility**: the partner sees every policy, and can open and download every document. There is no hide switch.

## Part A — Savings

- **New types**: `deposit` (Term deposit / Indėlis) and `child_fund` (Children's fund / Vaikų fondas). The second and third pension pillars already exist.
- **Groups**: one per type, in this order: bank accounts, deposits, investments, cash, other, second pillar, third pillar, children's funds. (The first version put everything except pension and children's funds in one group.)
- Each group has its own heading and total. Groups with no entries, or with a total of 0, are not shown. When entries are left out that way (usually because they have no amount), a small button reveals them, so their owner can still edit them. The "entries without an amount are not included" hint stays with the groups it applies to.
- Existing entries need no migration: every entry goes to its type's group by itself. Someone who recorded a deposit as "Bank account" or "Other" changes its type by hand.

### Changes
- Migration: replace the `kind` CHECK on `savings_entries` with one that includes the two new values.
- Backend: add them to `SavingsEntryEntity.Kinds`, with tests. No new endpoints.
- App: `SavingsKind` in `shared/types/family.ts`, `KINDS` in `SavingsEntryDialog`, a `groupSavings` helper in `lib.ts`, grouped rendering in `SavingsCard`, en + lt strings.
- 1.1.0 builds show a raw translation key for the new types until they are replaced with 1.2.0.

## Part B — Insurance

A new card on the Family screen, below Savings.

- **Per policy**: type (`car`, `home`, `travel`, `health`, `life`, `other`), what is insured (e.g. "Golf, kasko"), insurer, and optionally policy number, valid until, cost per year and a note.
- **Expiry**: the soonest to expire comes first. A policy is marked "Expires soon" from 30 days before the date and "Expired" after it. This shows only in the app.
- **Cost is information only** and is not added to "Needed every month": the payment is often already a recurring expense and would be counted twice.
- **Renewal**: edit the policy and change the date and the document. No history of earlier policies.

### Data model
`insurance_policies (id, user_id, kind CHECK (…), name, insurer, policy_number NULL, valid_until DATE NULL, yearly_cost NUMERIC(12,2) NULL CHECK >= 0, note NULL, created_at, updated_at)`

Index on `user_id`, the `handle_updated_at` trigger, RLS with an own-row SELECT policy only.

### API (types in `shared/types/family.ts`)
| Method | Path | Body → response |
|---|---|---|
| GET | `/v1/family` | `FamilyOverview` gains `insurance: InsurancePolicy[]` |
| POST | `/v1/insurance` | `SaveInsurancePolicyRequest` → 201 `InsurancePolicy` |
| PUT | `/v1/insurance/{id}` | `SaveInsurancePolicyRequest` → 200 `InsurancePolicy`; 404 when not the owner |
| DELETE | `/v1/insurance/{id}` | → 204; 404 when not the owner |

Built like savings: `InsurancePolicyEntity`, `IInsuranceRepository`, `InsuranceFunctions`, then `InsuranceCard` and `InsurancePolicyDialog` in the app.

## Part C — Policy documents

- Up to 5 files per policy, 10 MB each: PDF, JPEG or PNG.
- Either partner can open them. Only the owner can add or delete them.

### Storage: Supabase Storage, private bucket
Nothing in the app stores files yet. Supabase Storage is preferred over a new S3 bucket because it already runs in the local stack, the backend already holds the service key, the bucket can be created in a migration, and the files stay with a provider the privacy policy already lists. S3 would need a Terraform module, IAM permissions, bucket CORS and a local substitute.

The bucket is private, has no client policies, and enforces the size and file types itself. Files are stored under `{user_id}/{document_id}`; the original file name is kept only in the database.

### Flow
Files don't go through the API, because Lambda limits a request to 6 MB.

1. The app asks to add a document. The backend checks ownership and limits, inserts a row and returns a signed upload URL.
2. The app uploads straight to storage, then confirms. The backend checks that the file is there and sets `uploaded_at`. Unconfirmed documents are never listed, and those older than a day are removed on the owner's next upload.
3. To open one, the backend checks that the caller is the owner or in the same family and returns two signed URLs valid for 5 minutes, one to open and one to download.

After leaving the family, the former partner can get no new links. One issued just before still works until it runs out.

### Data model
`insurance_documents (id, policy_id → insurance_policies ON DELETE CASCADE, user_id, file_name, content_type, size_bytes, uploaded_at NULL, created_at)`, with RLS as above.

### API
| Method | Path | Body → response |
|---|---|---|
| POST | `/v1/insurance/{id}/documents` | `CreateInsuranceDocumentRequest` (name, type, size) → 201 document id + upload URL; 404 when not the owner, 409 at the file limit |
| POST | `/v1/insurance/documents/{id}/complete` | → 200 `InsuranceDocument`; 409 when the file has not arrived, 404 when not the owner |
| GET | `/v1/insurance/documents/{id}/url` | → `InsuranceDocumentLink` (open and download URLs); 404 unless owner or family member |
| DELETE | `/v1/insurance/documents/{id}` | → 204; 404 when not the owner |

### Deleting
Deleting a database row does not delete the file, so files always go first, then rows:
- deleting a document or a policy;
- deleting the account: remove the user's files before `DeleteAllDataAsync`, by listing the user's folder, so that files without a row go too. If storage fails, stop with 502 and let the user retry.

### App
- `expo-document-picker` is a new native module: bump `version` in `app/app.json` (1.1.0 → 1.2.0) and make new builds.
- Uploads use `expo-file-system` on phones and `fetch` on the web (`documentFiles.ts` / `documentFiles.web.ts`).
- Open: the in-app browser (`expo-web-browser`) on phones, a new tab on the web. Download: the share sheet on iOS (Safari would only display the PDF), the system browser on Android and the web.
- Taking a photo of a paper policy in the app is left out; a saved image can still be attached.

## Privacy and legal

In en and lt, with `LEGAL_LAST_UPDATED` bumped:
- **Privacy policy**: insurance details (B) and documents (C) in sections 2, 6 and 7. Section 2 no longer says that photos are never collected, warns that policies often contain a personal code, an address or health details, and states that files are not sent to AI.
- **Delete-account page and Family sharing texts** (`family.sharedVisible`, `family.linkedDescription`, `family.leaveDescription`): mention insurance.
- **People already linked** agreed to share savings and recurring expenses, not insurance. The policy form says that the partner will see the policy and its documents.
- **App Store privacy label and Play Data safety form** (by hand, not done yet): add files and documents before releasing 1.2.0.

## Out of scope
- Push or email reminders before a policy expires; they belong with [phase 7](phase-7-notifications.md).
- Reading the policy's details from the PDF with AI.
- Deposit interest rates and end dates.

## To check after deploying
- Signed uploads with the production service key (tested locally with a legacy JWT key; `SupabaseServiceKey` also covers the newer format).
- The Supabase plan's storage limit, and that database backups do not cover stored files.
- Attaching, opening and downloading a PDF on real iOS and Android devices.

## Definition of done
- **A**: every savings type has its own group and total; a deposit can be added; existing entries are intact.
- **B**: with two linked accounts, each sees the other's policies and cannot edit them; expiry labels are right on the boundary days.
- **C**: one partner attaches a PDF and the other opens it on web, iOS and Android; an unlinked account gets 404; deleting a policy or an account leaves no files in the bucket.
- Backend tests cover validation, ownership and family access. Lint and typecheck pass.

## Deployment order
Migration → backend → web (the deploy workflow does this), then native builds of 1.2.0.
