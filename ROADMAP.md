# Roadmap

Each item names the user problem it solves. The user is someone with a pile of personal notes and PDFs who wants answers they can trust, with the source in front of them. "Now" is being worked on, "Next" is committed and ordered, "Later" is planned but not scheduled. Shipped work moves to [CHANGELOG.md](./CHANGELOG.md).

The project's own milestones (0–4) are complete; see the [README](./README.md#milestones) and [`docs/JOURNAL.md`](docs/JOURNAL.md). This roadmap covers what comes after.

## Now

- **Screenshots of a full run with a cited answer.** *Problem:* a reviewer can't see the core promise (an answer with its source) without installing .NET, Postgres and a Gemini key. The non-AI screens and error states are in the README; the answer screens need a real run, either locally or in a CI end-to-end job with a Gemini key. Never a staged answer.

## Next

1. **Post-hoc citation check on answers.** *Problem:* prompt-only grounding "is not bulletproof" (ADR-0006); a confident answer that quietly uses outside knowledge is the worst failure for a notes tool. Verify each cited chunk actually contains the claim, and fall back to "not in your notes" when it doesn't.

## Later

- **Per-IP rate limit and daily `/ask` cap** (deferred in [ADR-0012](docs/decisions/0012-public-deployment-defense-in-depth.md)). *Problem:* needed only if the app is ever hosted publicly, where anyone with the password could exhaust the Gemini quota for everyone.
- **Hosted demo (e.g. Cloudflare Tunnel or a container host).** *Problem:* people who won't clone and run the repo can't try it. Scoped out on purpose in [ADR-0013](docs/decisions/0013-ship-on-github-not-the-cloud.md); revisit only if a live link becomes worth the upkeep.
- **Delete / re-index a document from the UI.** *Problem:* today the only way to remove a bad upload is resetting the whole database.
