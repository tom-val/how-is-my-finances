-- AI year review: a new ai_jobs type. The job's request_body keeps the figures the text was written
-- for and response_body the text, so the latest completed job is the stored review.
-- See docs/phases/phase-12-year-review.md.
ALTER TABLE public.ai_jobs DROP CONSTRAINT ai_jobs_job_type_check;
ALTER TABLE public.ai_jobs ADD CONSTRAINT ai_jobs_job_type_check
    CHECK (job_type IN ('categorise_bank_transactions', 'parse_bank_notifications', 'year_review'));
