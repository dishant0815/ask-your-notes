# Changelog

Notable changes to Ask Your Notes. Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Milestone history before November 2026 is summarized from the commit log; the full story is in [`docs/JOURNAL.md`](docs/JOURNAL.md).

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
