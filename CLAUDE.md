# How Are My Finances — AI Context

Personal finance tracking app. Monorepo with separate frontend, backend, infra, and database directories.

## Project Structure

- `app/` — **Finansai**: Expo SDK 58 + React Native + expo-router + NativeWind app (iOS, Android, Web). Serves `finances.valiunas.dev` (web export) and ships to the stores via EAS
- `frontend/` — Legacy Vite + React PWA, kept as the reference until the app is verified at parity, then deleted. No longer deployed
- `backend/src/HowAreMyFinances.Api/` — C# .NET 10 AWS Lambda, Minimal API
- `backend/tests/HowAreMyFinances.Api.Tests/` — xUnit tests
- `supabase/` — Supabase CLI config + migrations (local dev via `supabase start`)
- `supabase/migrations/` — PostgreSQL migrations (applied in order)
- `database/migrations/` — Original migration files (reference copy)
- `backend/src/authorizer/` — Node.js Lambda authorizer (JWT validation, ES256/jose)
- `backend/src/ai-processor/` — Node.js Lambda (SQS) for AI jobs: categorise bank transactions, parse bank notifications, write the year wrap-up (OpenAI `gpt-6-luna`)
- `app/modules/bank-notifications/` — local Expo module (Android `NotificationListenerService`) for the "Bank notifications" transaction source
- `infra/modules/` — Terraform modules (api-gateway, lambda, lambda-authorizer, ai-processor, s3-frontend, cloudfront, supabase)
- `infra/environments/dev/` — Dev environment Terraform composition
- `shared/types/` — Shared TypeScript types (imported by frontend via `@shared` alias)
- `docs/phases/` — Implementation phase plans

## Key Commands

### App (Finansai)
```bash
cd app && npm run web               # Expo web at localhost:6173 (same port the backend CORS and Supabase redirects expect)
cd app && npm run ios               # Native debug build in the iOS Simulator (no Expo Go: native modules)
cd app && npm run android           # Native debug build in the Android emulator
cd app && npm run lint              # ESLint (expo lint)
cd app && npm run typecheck         # TypeScript check
cd app && npm run export:web        # Production web export to app/dist
cd app && eas build --profile preview --platform all   # Internal native builds (or the eas-build.yml workflow)
cd app && eas update --branch preview --environment production   # OTA update (or eas-update.yml)
```

### Legacy frontend
```bash
cd frontend && npm run dev          # Dev server at localhost:6173
cd frontend && npm run build        # Production build
cd frontend && npm run lint         # ESLint
cd frontend && npm run typecheck    # TypeScript check
cd frontend && npm run test         # Vitest
```

### Backend
```bash
cd backend && dotnet build          # Build all projects
cd backend && dotnet test           # Run all tests
cd backend/src/HowAreMyFinances.Api && dotnet run  # Run locally
```

### Local Supabase
```bash
supabase start                      # Start local stack (Docker)
supabase db reset                   # Apply migrations + seed data
supabase status                     # Show connection details
supabase stop                       # Stop local stack
```

## Conventions

- **Language**: British English in code, comments, and UI (en translations). Lithuanian for lt translations.
- **App state**: TanStack Query for server state. React Context for auth and theme only. No Redux/Zustand.
- **API client**: `app/src/api/client.ts` — fetch wrapper with Supabase JWT injection. Config from `EXPO_PUBLIC_*` (`app/src/lib/config.ts`; `app/.env` locally, the EAS "production" environment for native builds/OTA, the deploy workflow for web).
- **Feature structure**: `app/src/features/{name}/screens/`, `components/`, `hooks/`. Routes in `app/src/app/` (expo-router) are thin re-exports of screens.
- **UI**: NativeWind classes + the shadcn-style kit in `app/src/components/ui/` (Button, Card, Input, Dialog, ConfirmDialog, Select, BottomSheet, DateInput, toast…). Every string goes in `<Text>`, icons via `<Icon as={…} />`. Colour tokens live in `app/src/theme/palette.ts` and are applied as CSS variables by `ThemeProvider` (light/dark/system + accent).
- **Keyboard**: `react-native-keyboard-controller` (one `KeyboardProvider` in the root layout; with it Android never resizes for the keyboard). Inputs go inside `Screen`, `Dialog`, `BottomSheet` or `KeyboardAwareScrollView` from `app/src/components/ui/keyboard-aware-scroll-view.tsx` — never a plain `ScrollView` or React Native's `KeyboardAvoidingView`. Adding a native module means bumping `version` in `app/app.json` (runtimeVersion follows it) so OTA updates don't reach builds without it.
- **Storage**: `app/src/lib/storage.ts` (localStorage; expo-sqlite polyfill on native). The Supabase session is stored there too.
- **i18n**: `app/src/i18n/{en,lt}/translation.json` — use `useTranslation()` hook. Category names come from DB (`name_en`/`name_lt` for system, `name` for user-created).
- **Native**: app id `com.tomval.finansai`, scheme `finansai://`, EAS project `@smikis/finansai`. `ios/` and `android/` are generated (CNG) and gitignored — configure via `app/app.json`.
- **Database**: All tables have RLS enabled. Use `(SELECT auth.uid())` in policies for performance.
- **Backend auth (production)**: Node.js Lambda authorizer validates Supabase JWT (ES256 via `jose`). User ID passed to .NET Lambda via API Gateway authorizer context. Read by `AuthorizerContextMiddleware`.
- **Backend auth (local dev)**: `AuthMiddleware.cs` validates JWT directly via OIDC discovery. Switched by `ASPNETCORE_ENVIRONMENT` (Production vs Development).
- **Backend DB access**: Npgsql with service role key, always filter by validated `user_id`.
- **Stored files**: only insurance documents, in the private Supabase Storage bucket `insurance-documents` at `{user_id}/{document_id}`. Clients reach them through signed URLs from the API (`IDocumentStorage`); always delete the file before its row.
- **Money**: `NUMERIC(12, 2)` in DB, `decimal` in C#, `number` in TypeScript.
- **Dependencies**: Pin exact versions (no `^` or `~`).

## Architecture

- Frontend authenticates directly with Supabase Auth
- Frontend sends Supabase JWT to backend API via `Authorization: Bearer` header
- API Gateway v2 (HTTP API) with Lambda authorizer (Node.js) validates JWT, passes `userId` in context
- .NET Lambda reads `userId` from authorizer context, queries Supabase PostgreSQL via Npgsql
- .NET Lambda runs on ARM64 (Graviton) with 512 MB memory
- DB connection via Supabase Supavisor transaction-mode pooler (IPv4, port 6543) with `Pooling=false` (server-side pooling only)
- Web app (Expo `web.output: "single"` export) served from S3 + CloudFront; native apps via EAS Build, JS updates via EAS Update (manual workflows)

## Implementation Phases

Progress tracker for feature development. Each phase has a detailed plan in `docs/phases/`.

| # | Phase | Status | Description |
|---|-------|--------|-------------|
| 1 | [PWA & Mobile](docs/phases/phase-1-pwa-mobile.md) | Done | Mobile-first design, PWA install, bottom nav, touch UX |
| 2 | [Expenses CRUD](docs/phases/phase-2-expenses-crud.md) | Done | Core expense management within months |
| 3 | [Categories Management](docs/phases/phase-3-categories-management.md) | Done | Custom category create/edit/delete |
| 4 | [Recurring Expenses](docs/phases/phase-4-recurring-expenses.md) | Done | Templates that auto-generate monthly |
| 5 | [Month Dashboard](docs/phases/phase-5-month-dashboard.md) | Done | Category breakdown, days remaining, progress bars |
| 6 | [Settings & Profile](docs/phases/phase-6-settings-profile.md) | Done | Language, currency, display name, theme toggle, accent colour |
| 7 | Insights & Analytics | Done | Time period selector, category/vendor aggregation, monthly trend, income vs expenses charts |
| 8 | [Notifications](docs/phases/phase-7-notifications.md) | Not Started | Spending threshold alerts |
| 9 | [Receipt OCR](docs/phases/phase-8-receipt-ocr.md) | Not Started | Premium: scan receipts, auto-extract expenses |
| 10 | [Bank Integration](docs/phases/phase-9-bank-integration.md) | In Progress | Enable Banking (PSD2) + Android notification source → reviewable suggestions inbox with AI categorisation |
| 11 | [Family & Insights improvements](docs/phases/phase-11-family.md) | In Progress | Family overview of two linked partners (recurring expenses by priority, savings), all categories and exclude-recurring in Insights |
| 12 | [Year wrap-up](docs/phases/phase-12-year-review.md) | In Progress | "Wrapped"-style story of the year on Insights: figures from the API, comments and tips by AI |
| 13 | [Savings groups & Insurance](docs/phases/phase-13-savings-insurance.md) | In Progress | Pension and children's funds apart from other savings, deposits, insurance policies with attached documents |

### What's Already Done
- Infrastructure: Terraform (API Gateway, Lambda, S3, CloudFront, Supabase)
- CI/CD: GitHub Actions pipeline (infra → DB migrations → backend → authorizer → web app + EAS env sync); manual `eas-build.yml` / `eas-update.yml`
- Auth: Supabase Auth + Lambda authorizer + JWT middleware
- Database: Full schema with RLS (all tables created, including future ones)
- Backend: Months CRUD + Expenses CRUD + Categories CRUD + Recurring Expenses CRUD + Profile GET/PUT + Analytics GET + Bank (Enable Banking, notifications, inbox) + Family, savings and insurance (policies and documents) + Account DELETE + health endpoint
- Frontend: Login/Register, Month list/detail pages, Expenses, Categories, Recurring Expenses, Insights/Analytics, i18n (en/lt), PWA
- Month Dashboard: Category breakdown, days remaining, spending progress bar with colour coding
- Legal & account: public /privacy, /terms and /delete-account pages (en + lt); in-app account deletion in Settings → Account (`DELETE /v1/account` deletes stored files and all data, then the Supabase auth user via the admin API)
- Settings & Profile: Settings page with theme toggle (light/dark/system), accent colour picker (6 OKLCH presets), language/currency/display name with backend persistence
- Insights & Analytics: Time period selector (presets + custom range), top spending categories, monthly trend, income vs expenses, top vendors charts (recharts)
- Shared types: Month, Expense, Category, RecurringExpense, Profile, Analytics TypeScript interfaces
