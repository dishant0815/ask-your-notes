# Roadmap

Each item names the user problem it solves. The user is someone with a pile of personal notes and PDFs who wants answers they can trust, with the source in front of them. "Now" is being worked on, "Next" is committed and ordered, "Later" is planned but not scheduled. Shipped work moves to [CHANGELOG.md](./CHANGELOG.md).

The project's own milestones (0–4) are complete; see the [README](./README.md#milestones) and [`docs/JOURNAL.md`](docs/JOURNAL.md). This roadmap covers what comes after.

## Now

- **README screenshots from a real local run.** *Problem:* a reviewer can't see what the app looks like without installing .NET, Postgres and a Gemini key. Add screenshots of the Documents, Upload and Chat screens.

## Next

1. **Backend unit tests + CI on every push.** *Problem:* chunking and the strict-grounding rules ([ADR-0006](docs/decisions/0006-strict-grounding-and-citations.md)) decide whether an answer can be trusted, and nothing re-checks them when code changes. Add tests for the chunker and grounding logic and a GitHub Actions workflow running `dotnet build`/`dotnet test` plus web lint and build.
2. **Post-hoc citation check on answers.** *Problem:* prompt-only grounding "is not bulletproof" (ADR-0006); a confident answer that quietly uses outside knowledge is the worst failure for a notes tool. Verify each cited chunk actually contains the claim, and fall back to "not in your notes" when it doesn't.

## Later

- **Per-IP rate limit and daily `/ask` cap** (deferred in [ADR-0012](docs/decisions/0012-public-deployment-defense-in-depth.md)). *Problem:* needed only if the app is ever hosted publicly, where anyone with the password could exhaust the Gemini quota for everyone.
- **Hosted demo (e.g. Cloudflare Tunnel or a container host).** *Problem:* people who won't clone and run the repo can't try it. Scoped out on purpose in [ADR-0013](docs/decisions/0013-ship-on-github-not-the-cloud.md); revisit only if a live link becomes worth the upkeep.
- **Delete / re-index a document from the UI.** *Problem:* today the only way to remove a bad upload is resetting the whole database.
