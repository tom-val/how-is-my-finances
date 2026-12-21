-- =============================================================================
-- Family overview (Phase 11): partners keep separate budgets but see each other's recurring
-- expenses (classified by priority) and where their savings are kept.
-- See docs/phases/phase-11-family.md.
-- =============================================================================

ALTER TABLE public.recurring_expenses
    ADD COLUMN priority TEXT CHECK (priority IN ('essential', 'nice_to_have', 'savings'));

CREATE TABLE public.families (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- The primary key keeps a user in at most one family.
CREATE TABLE public.family_members (
    user_id UUID PRIMARY KEY REFERENCES auth.users(id) ON DELETE CASCADE,
    family_id UUID NOT NULL REFERENCES public.families(id) ON DELETE CASCADE,
    joined_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (user_id, family_id)             -- target of the family_invites foreign key
);

-- One outstanding invite per family; a new one replaces it.
CREATE TABLE public.family_invites (
    family_id UUID PRIMARY KEY REFERENCES public.families(id) ON DELETE CASCADE,
    code TEXT NOT NULL UNIQUE,
    created_by UUID NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    -- An invite stops working as soon as its creator is no longer in the family.
    FOREIGN KEY (created_by, family_id)
        REFERENCES public.family_members(user_id, family_id) ON DELETE CASCADE
);

-- Where money is kept. Informational only; never store account numbers here.
CREATE TABLE public.savings_entries (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
    kind TEXT NOT NULL CHECK (kind IN (
        'bank_account', 'pension_second_pillar', 'pension_third_pillar', 'investment', 'cash', 'other')),
    institution TEXT NOT NULL,
    amount NUMERIC(12, 2) CHECK (amount >= 0),
    note TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX idx_family_members_family_id ON public.family_members(family_id);
CREATE INDEX idx_family_invites_created_by ON public.family_invites(created_by, family_id);
CREATE INDEX idx_savings_entries_user_id ON public.savings_entries(user_id);

CREATE TRIGGER set_updated_at BEFORE UPDATE ON public.savings_entries
    FOR EACH ROW EXECUTE FUNCTION public.handle_updated_at();

ALTER TABLE public.families ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.family_members ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.family_invites ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.savings_entries ENABLE ROW LEVEL SECURITY;

-- Own rows only, read-only for clients. Everything that crosses from one member to another
-- goes through the backend (service role), which checks membership.
CREATE POLICY "Users can view own family"
    ON public.families FOR SELECT TO authenticated
    USING (id IN (SELECT family_id FROM public.family_members WHERE user_id = (SELECT auth.uid())));
CREATE POLICY "Users can view own family membership"
    ON public.family_members FOR SELECT TO authenticated
    USING (user_id = (SELECT auth.uid()));
CREATE POLICY "Users can view own family invites"
    ON public.family_invites FOR SELECT TO authenticated
    USING (created_by = (SELECT auth.uid()));
CREATE POLICY "Users can view own savings entries"
    ON public.savings_entries FOR SELECT TO authenticated
    USING (user_id = (SELECT auth.uid()));
