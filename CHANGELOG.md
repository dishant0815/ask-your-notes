# Changelog

Notable changes to Ask Your Notes. Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Milestone history before November 2026 is summarized from the commit log; the full story is in [`docs/JOURNAL.md`](docs/JOURNAL.md).

## 2026-12-01

### Added
- README screenshots of the login gate, empty Documents list, Upload, Chat before asking, a refused upload and the Gemini-unavailable chat state, captured from the real web build with the backend stubbed (no AI answer shown); two new troubleshooting rows for the new error messages.

### Changed
- Web app empty, loading and error states, reviewed screen by screen with the backend's responses stubbed in Playwright (server down, slow, empty list, 401, rejected upload, server error, Gemini unavailable):
  - Errors are written for the person using the app instead of raw status lines like `POST /docs failed (400): {"error":...}`. The server's own `error` message is shown when it sends one; an unreachable backend says so and names the URL.
  - Every call has a time limit (15 s list, 60 s ask, 120 s upload), so a hung backend ends in a message instead of an endless spinner.
  - "Try again" on Documents, Upload and Chat for failures that can succeed on retry (not for refused input such as a wrong file type).
  - The login screen explains why it reappeared after the server rejects the password, instead of silently returning.
  - Upload checks file type (.txt/.pdf), empty files and the 5 MB limit before sending, using the same limits as the API, and says embedding a large PDF can take up to a minute.
  - Chat takes one question at a time (send and example buttons are disabled while an answer is pending), caps questions at the API's 1,000 characters, and marks an answer with no sources as "No source cited".

### Fixed
- A "not in your notes" answer no longer lists sources. Retrieval always returns the five nearest chunks, so when the model read them and replied "I couldn't find that in your notes", the chat still showed "5 sources" under the refusal, which looked like evidence for an answer that doesn't exist. `AskService` now drops the citations when the reply is the grounding prompt's not-found sentence (tolerant of quotes, curly apostrophes and a missing full stop). 6 new xUnit cases (22 total), including one that keeps citations for a partial answer that only mentions a gap.
- A Gemini failure (quota used up, outage, timeout, rejected key) during upload or ask returned an empty HTTP 500. The Gemini services now raise `AiProviderUnavailableException`, and the API answers 503 with a plain message ("The Gemini free-tier quota is used up for now. Your file was not saved. Try again in a minute."). The provider's raw error stays in the server log; the API key, which is part of the request URL, is never included.

## 2026-11-30

### Added
- Backend unit tests (`backend/tests/AskYourNotes.Tests`, xUnit, 16 cases) covering the rules that decide whether an answer can be trusted: the chunker's size, overlap and lossless reassembly (ADR-0005); `/ask` sending the model only the retrieved chunks and returning each one as a citation, the top-5 retrieval setting, the "not in your notes" answer when retrieval is empty without calling the model (ADR-0006), and rejecting an empty question before any paid API call; and ingestion refusing a file with no extractable text before embedding or saving anything. Hand-written fakes stand in for Postgres and Gemini, so the tests need neither.
- GitHub Actions CI on every push and pull request: backend restore, build and tests; web lint and production build.

## 2026-11-27

### Fixed
- Web lint failed (`react-hooks/set-state-in-effect` in `app/AuthGate.tsx`). The login gate now reads the stored password with `useSyncExternalStore` instead of setting state inside an effect. Behavior is unchanged: nothing renders before hydration (no login-screen flash), unlocking shows the app, the session survives a reload, and a cleared password (401 or another tab) brings the login screen back.
- README said the web app uses Next.js 15; it uses Next.js 16.

### Added
- `ROADMAP.md` and this changelog; README notes this is a portfolio project on mock/sample data.

## 2026-05-30 — Milestone 4
- Shared-password gate on the API and web app, request size limits ([ADR-0012](docs/decisions/0012-public-deployment-defense-in-depth.md)).
- Multi-stage backend Dockerfile.
- Shipped as a GitHub-hosted project instead of a public deployment ([ADR-0013](docs/decisions/0013-ship-on-github-not-the-cloud.md)); run-from-fresh guide in the README.

## 2026-05-29 — Milestone 3
- Next.js web app with Documents, Upload and Chat screens, replacing the planned Android client ([ADR-0011](docs/decisions/0011-web-frontend-supersedes-android.md)).
- `GET /docs` to list uploaded documents; CORS for the local web app.

## 2026-05-28 — Milestone 2
- .NET 10 backend (Clean Architecture): `POST /docs` ingest and `POST /ask` with grounded, cited answers.

## 2026-05-27 — Milestones 0–1
- Dev environment, Postgres + pgvector, and a standalone embedding demo.
