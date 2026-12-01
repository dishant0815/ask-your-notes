// Thin typed client for the Ask Your Notes backend.
//
// One module, three calls -- the entire contract between the web app and the
// .NET API. Keeping it in one place means the rest of the app (pages,
// components) never builds a fetch by hand and the TypeScript types travel
// with every response.

import { clearPassword, getPassword } from "./auth";

const BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5057";

// -- Errors -----------------------------------------------------------------

/** Thrown when the API rejects our credentials. UI re-shows the login screen. */
export class UnauthorizedError extends Error {
  constructor(message = "Unauthorized.") {
    super(message);
    this.name = "UnauthorizedError";
  }
}

/**
 * Every other failure, with a message written for the person using the app
 * (not a raw status line or JSON body), plus a hint about whether retrying
 * can help. `kind` lets pages pick the right wording or action.
 */
export class ApiError extends Error {
  constructor(
    message: string,
    readonly kind: "unreachable" | "timeout" | "rejected" | "unavailable" | "server",
    readonly status?: number,
  ) {
    super(message);
    this.name = "ApiError";
  }

  /** Worth a "Try again" button: the same request may work in a moment. */
  get retryable(): boolean {
    return this.kind !== "rejected";
  }
}

// How long each call may take before we give up and say so, instead of
// leaving a spinner up forever. Upload embeds every chunk with Gemini, so it
// gets the longest budget.
const TIMEOUT_MS = { list: 15_000, upload: 120_000, ask: 60_000 } as const;

// -- Types mirror the backend DTOs -----------------------------------------

export type DocumentSummary = {
  documentId: string;
  fileName: string;
  uploadedAtUtc: string; // ISO 8601 from the server
  chunkCount: number;
};

export type IngestResult = {
  documentId: string;
  fileName: string;
  chunkCount: number;
};

export type Citation = {
  documentId: string;
  fileName: string;
  ordinal: number;
  snippet: string;
};

export type AskResult = {
  answer: string;
  sources: Citation[];
};

// -- Internal helpers -------------------------------------------------------

function authHeader(): HeadersInit {
  const pw = getPassword();
  return pw ? { Authorization: `Bearer ${pw}` } : {};
}

/** fetch() with a timeout, turning network failures into ApiErrors. */
async function request(path: string, init: RequestInit, timeoutMs: number, action: string): Promise<Response> {
  try {
    return await fetch(`${BASE_URL}${path}`, { ...init, signal: AbortSignal.timeout(timeoutMs) });
  } catch (e) {
    if (e instanceof DOMException && (e.name === "TimeoutError" || e.name === "AbortError")) {
      throw new ApiError(
        `${action} took longer than ${Math.round(timeoutMs / 1000)} seconds, so we stopped waiting. The server may be busy; try again.`,
        "timeout",
      );
    }
    // fetch() rejects with a TypeError when the server can't be reached at
    // all (not running, wrong URL, CORS refused).
    throw new ApiError(
      `Can't reach the Ask Your Notes server at ${BASE_URL}. Check that the backend is running, then try again.`,
      "unreachable",
    );
  }
}

/** The backend sends `{ "error": "..." }` for every failure it expects. */
async function serverMessage(res: Response): Promise<string | null> {
  const text = await res.text().catch(() => "");
  try {
    const body = JSON.parse(text) as { error?: unknown };
    if (typeof body.error === "string" && body.error.trim()) return body.error.trim();
  } catch {
    /* not JSON -- fall through */
  }
  return null;
}

async function handleResponse(res: Response, action: string): Promise<Response> {
  if (res.status === 401) {
    clearPassword("That password didn't work. Please re-enter it.");
    throw new UnauthorizedError("Wrong password. Please re-enter.");
  }
  if (res.ok) return res;

  const message = await serverMessage(res);
  if (res.status >= 400 && res.status < 500) {
    // The request itself was refused (bad file type, too large, empty question).
    throw new ApiError(message ?? `${action} was refused (${res.status}).`, "rejected", res.status);
  }
  if (res.status === 503) {
    throw new ApiError(message ?? "The AI provider is unavailable right now. Try again in a minute.", "unavailable", 503);
  }
  throw new ApiError(
    `${action} failed because of a server error (${res.status}). Try again; if it keeps happening, check the backend logs.`,
    "server",
    res.status,
  );
}

// -- Calls ------------------------------------------------------------------

/** GET /docs -- list all uploaded documents, newest first. */
export async function listDocuments(): Promise<DocumentSummary[]> {
  const action = "Loading your documents";
  const res = await request("/docs", { cache: "no-store", headers: authHeader() }, TIMEOUT_MS.list, action);
  await handleResponse(res, action);
  return res.json();
}

/** POST /docs (multipart) -- upload a .txt or .pdf, returns the new doc + chunk count. */
export async function uploadDocument(file: File): Promise<IngestResult> {
  const form = new FormData();
  form.append("file", file);
  const action = "The upload";
  const res = await request("/docs", { method: "POST", body: form, headers: authHeader() }, TIMEOUT_MS.upload, action);
  await handleResponse(res, action);
  return res.json();
}

/** POST /ask -- send a question, get an answer + source citations back. */
export async function ask(question: string): Promise<AskResult> {
  const action = "Answering";
  const res = await request(
    "/ask",
    {
      method: "POST",
      headers: { "Content-Type": "application/json", ...authHeader() },
      body: JSON.stringify({ question }),
    },
    TIMEOUT_MS.ask,
    action,
  );
  await handleResponse(res, action);
  return res.json();
}
