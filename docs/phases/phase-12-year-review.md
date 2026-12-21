# Phase 12 — Year wrap-up

A full-screen, "Wrapped"-style story of the user's year: fun to flip through, but with figures that are always right.

## Status: Implemented, not deployed. Checked on web with OpenAI's replies stubbed; the real model's texts and iOS/Android devices are not yet checked

## How it works

- **The API works out every figure** (`YearReviewCalculator`); the AI only writes comments around them. `GET /v1/year-review/{year}` returns the figures and, if written, the text.
- `POST /v1/year-review/{year}` `{language}` queues a `year_review` job (`ai_jobs` + SQS, same pipeline as bank categorisation) and returns `{jobId}`; the app polls it like the other AI jobs. A job already running for that year is reused. At most 10 per user per 24 hours (429).
- **No new table**: the latest completed `year_review` job of the year is the stored review. It keeps the figures it was written about, and those are shown with it, so text and figures always agree. If expenses changed since, the API sets `isOutdated` and the app offers a rewrite.
- **Works without AI**: every slide shows its figures without a comment, so "Just the numbers" is available before, during and after a failed attempt.

## Keeping the AI honest

- The prompt forbids calculating. The processor also checks each text: if it contains a number that isn't in the figures (within 1 % rounding; counts up to 12 always pass), that text is dropped and the slide has no comment. Claims in words ("twice as much") are not caught.
- Tone: playful about everyday things, never about health, debt, children or donations; no investment, credit, tax or legal advice.

## Privacy

Sent to OpenAI: totals, month totals, top category names, the favourite vendor, item and vendor names of the three biggest unplanned purchases, and a rough level of income left over ("some", "a lot"). Not sent: the income, the exact percentage left over (income could be worked out from it), names, ids, or other expenses. Nothing is sent until the user presses the button, and the screen says what is sent. `ai_jobs.request_body` in our own database does hold the full figures, income included.

## Definitions

- Months still in the future are left out; the current month counts in totals but is never the "lowest" month.
- "Unplanned" is everything not generated from a recurring expense. Favourite vendor, biggest purchases, busiest weekday and quiet days use unplanned spending only.
- Comparisons with last year use monthly averages and need at least three months of data in both years.
