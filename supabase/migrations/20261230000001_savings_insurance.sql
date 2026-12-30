-- =============================================================================
-- Savings groups + Insurance (Phase 13): two more savings kinds, insurance policies and the
-- documents attached to them.
-- See docs/phases/phase-13-savings-insurance.md.
-- =============================================================================

ALTER TABLE public.savings_entries
    DROP CONSTRAINT savings_entries_kind_check,
    ADD CONSTRAINT savings_entries_kind_check CHECK (kind IN (
        'bank_account', 'deposit', 'investment', 'cash', 'other',
        'pension_second_pillar', 'pension_third_pillar',
        'child_fund'));

-- Informational only, like savings: the cost is never counted in months or in the family's total.
CREATE TABLE public.insurance_policies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
    kind TEXT NOT NULL CHECK (kind IN ('car', 'home', 'travel', 'health', 'life', 'other')),
    name TEXT NOT NULL,
    insurer TEXT NOT NULL,
    policy_number TEXT,
    valid_until DATE,
    yearly_cost NUMERIC(12, 2) CHECK (yearly_cost >= 0),
    note TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- The file itself is in the storage bucket below, at {user_id}/{id}. Deleting a row does not delete
-- the file, so the backend always removes the file first.
CREATE TABLE public.insurance_documents (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    policy_id UUID NOT NULL REFERENCES public.insurance_policies(id) ON DELETE CASCADE,
    user_id UUID NOT NULL REFERENCES auth.users(id) ON DELETE CASCADE,
    file_name TEXT NOT NULL,
    content_type TEXT NOT NULL,
    size_bytes BIGINT NOT NULL CHECK (size_bytes > 0),
    -- Null until the backend has seen the file in storage; such rows are never listed.
    uploaded_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX idx_insurance_policies_user_id ON public.insurance_policies(user_id);
CREATE INDEX idx_insurance_documents_policy_id ON public.insurance_documents(policy_id);
CREATE INDEX idx_insurance_documents_user_id ON public.insurance_documents(user_id);

CREATE TRIGGER set_updated_at BEFORE UPDATE ON public.insurance_policies
    FOR EACH ROW EXECUTE FUNCTION public.handle_updated_at();

-- Own rows only, read-only for clients, as for the other family tables.
ALTER TABLE public.insurance_policies ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.insurance_documents ENABLE ROW LEVEL SECURITY;
CREATE POLICY "Users can view own insurance policies"
    ON public.insurance_policies FOR SELECT TO authenticated
    USING (user_id = (SELECT auth.uid()));
CREATE POLICY "Users can view own insurance documents"
    ON public.insurance_documents FOR SELECT TO authenticated
    USING (user_id = (SELECT auth.uid()));

-- Private, and without policies on storage.objects: files are reached only through the short-lived
-- signed URLs the backend hands out after checking ownership or family membership.
-- Keep the limits in step with InsuranceDocumentEntity.
INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
VALUES ('insurance-documents', 'insurance-documents', false, 10485760,
        ARRAY['application/pdf', 'image/jpeg', 'image/png']);
