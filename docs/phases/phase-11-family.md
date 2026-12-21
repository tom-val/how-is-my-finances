# Phase 11 — Family overview + Insights improvements

Two partners each keep their own budget. They want one place that shows what the family needs every month for loans and subscriptions, and where its savings are, without merging the budgets.

## Status: Implemented, not deployed. Checked on web with two linked local accounts; not yet on iOS or Android devices

## Part A — Family

An **overview only**: nothing here changes either person's months, expenses or insights.

- **Recurring expenses of all members**, active ones only, with a monthly total and per-member totals.
- **Priority** per recurring expense: `essential` (Privaloma), `nice_to_have` (Nice to have), `savings` (Taupymas). Unset until classified. Any family member can classify any item, so one person can go through the whole list. The breakdown shows the total and share per priority, including "Unassigned".
- **Savings**: what is kept where (bank account, second/third pension pillar, investment, cash, other). The amount is optional. Entries belong to the member who added them; everyone in the family sees them, only the owner edits them. Never store account numbers.

### Linking
- One member creates an invite code (10 characters, single use, valid 7 days, newest replaces the previous one) and passes it on; the other enters it. Both sides therefore act before anything is shared.
- A family is at most two people: creating an invite is refused with 409 once two are linked, so neither can let a third person in without the other agreeing.
- A user is in at most one family. Joining is refused with 409 when the user already shares a family with someone else; a family where they are alone is replaced silently.
- Leaving takes the member's own data with them, because recurring expenses and savings hang off `user_id`, not the family. The last one out deletes the family.
- Without a partner the section works for one person.

### Data model (`supabase/migrations/20261221000001_family.sql`)
- `recurring_expenses.priority TEXT NULL CHECK (…)`
- `families (id, created_at)`
- `family_members (user_id PK, family_id, joined_at)`; the PK enforces one family per user
- `family_invites (family_id PK, code UNIQUE, created_by, expires_at, created_at)`
- `savings_entries (id, user_id, kind, institution, amount NUMERIC(12,2) NULL CHECK >= 0, note, created_at, updated_at)`

RLS is enabled on all of them with own-row SELECT policies only; cross-member reads go through the backend, which checks membership.

### API (types in `shared/types/family.ts`)
| Method | Path | Body → response |
|---|---|---|
| GET | `/v1/family` | → `FamilyOverview` |
| POST | `/v1/family/invite` | → `FamilyInvite`; creates the family when there is none; 409 when already linked |
| POST | `/v1/family/join` | `JoinFamilyRequest` → 204; 404 unknown or expired code, 409 already in a shared family or own code |
| DELETE | `/v1/family/membership` | → 204; 404 when not in a family |
| PUT | `/v1/family/recurring-expenses/{id}/priority` | `UpdatePriorityRequest` → 204; 404 when it is not a family member's item |
| POST | `/v1/savings` | `SaveSavingsEntryRequest` → 201 `SavingsEntry` |
| PUT | `/v1/savings/{id}` | `SaveSavingsEntryRequest` → 200 `SavingsEntry`; 404 when not the owner |
| DELETE | `/v1/savings/{id}` | → 204; 404 when not the owner |

`POST`/`PUT /v1/recurring-expenses` also accept an optional `priority` (omitted or null on update = unchanged).

## Part B — Insights

- **All categories**: the category card lists the top 10 with a "show all" control, plus each category's share of the total.
- **Last year** preset, so the yearly review still works in January.
- **Exclude recurring** switch for the page (`excludeRecurring=true` on both analytics endpoints). It has to be applied in SQL, because the lists are cut to the top 20. It covers categories, top expenses, vendors, the monthly trend and the drill-down. "Income vs expenses" always includes everything and says so while the switch is on.
- Recurring means `expenses.is_recurring_instance`. An expense typed by hand, or accepted from the bank inbox without being linked to the recurring one, still counts as unplanned.

## Deployment order
Migration → backend → app, which the deploy workflow already does. Older app builds ignore the new fields.
