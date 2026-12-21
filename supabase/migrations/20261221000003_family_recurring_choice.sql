-- =============================================================================
-- Family overview (Phase 11): the owner chooses which recurring expenses the family sees, and items
-- can be added to the family overview alone.
-- See docs/phases/phase-11-family.md.
-- =============================================================================

ALTER TABLE public.recurring_expenses
    ADD COLUMN show_in_family BOOLEAN NOT NULL DEFAULT true;

-- Monthly costs that exist only in the family overview. Kept apart from recurring_expenses so that
-- they never generate an expense in anyone's month.
CREATE TABLE public.family_recurring_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
    item_name TEXT NOT NULL,
    amount NUMERIC(12, 2) NOT NULL CHECK (amount > 0),
    priority TEXT CHECK (priority IN ('essential', 'nice_to_have', 'savings')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX idx_family_recurring_items_user_id ON public.family_recurring_items(user_id);

CREATE TRIGGER set_updated_at BEFORE UPDATE ON public.family_recurring_items
    FOR EACH ROW EXECUTE FUNCTION public.handle_updated_at();

-- Own rows only, read-only for clients, as for the other family tables.
ALTER TABLE public.family_recurring_items ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Users can view own family recurring items"
    ON public.family_recurring_items FOR SELECT TO authenticated
    USING (user_id = (SELECT auth.uid()));
