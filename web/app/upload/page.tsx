"use client";
// Upload page: file picker + status. Drag-drop visual is CSS-only -- the input
// itself covers the drop zone with opacity-0 so any native drop works.

import { useState } from "react";
import Link from "next/link";
import { ApiError, uploadDocument, type IngestResult } from "@/lib/api";

type Status = "idle" | "uploading" | "done" | "error";

// Mirrors the backend's limits (Program.cs, ADR-0012) so obvious mistakes are
// caught before a slow upload, with the same wording the server would use.
const MAX_BYTES = 5_000_000;
const ALLOWED = [".txt", ".pdf"];

function checkFile(f: File): string | null {
  const name = f.name.toLowerCase();
  if (!ALLOWED.some((ext) => name.endsWith(ext))) {
    return `"${f.name}" isn't a .txt or .pdf file. Only plain-text notes and PDFs can be searched.`;
  }
  if (f.size === 0) return `"${f.name}" is empty, so there's nothing to search.`;
  if (f.size > MAX_BYTES) {
    return `"${f.name}" is ${(f.size / 1_000_000).toFixed(1)} MB; the limit is ${MAX_BYTES / 1_000_000} MB. Try splitting it.`;
  }
  return null;
}

export default function UploadPage() {
  const [file, setFile] = useState<File | null>(null);
  const [status, setStatus] = useState<Status>("idle");
  const [result, setResult] = useState<IngestResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [canRetry, setCanRetry] = useState(false);

  function chooseFile(f: File | null) {
    setFile(f);
    setResult(null);
    setCanRetry(false);
    const problem = f ? checkFile(f) : null;
    setError(problem);
    setStatus(problem ? "error" : "idle");
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!file || checkFile(file)) return;
    setStatus("uploading");
    setCanRetry(false);
    setError(null);
    setResult(null);
    try {
      const r = await uploadDocument(file);
      setResult(r);
      setStatus("done");
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
      setCanRetry(!(err instanceof ApiError) || err.retryable);
      setStatus("error");
    }
  }

  return (
    <section>
      <header className="mb-8">
        <h1 className="text-3xl font-semibold tracking-tight">Upload a document</h1>
        <p className="mt-1 text-sm text-zinc-500">
          We&apos;ll chunk it (~1000 chars), embed each piece with Gemini, and store everything in pgvector.
        </p>
      </header>

      <form id="upload-form" onSubmit={handleSubmit} className="space-y-5">
        <label className="surface group relative flex cursor-pointer flex-col items-center justify-center rounded-2xl border-2 border-dashed border-[color:var(--border)] p-10 text-center transition-colors hover:border-[color:var(--accent)]/60 hover:bg-[color:var(--accent-soft)]">
          <input
            type="file"
            accept=".txt,.pdf"
            onChange={(e) => chooseFile(e.target.files?.[0] ?? null)}
            className="absolute inset-0 cursor-pointer opacity-0"
          />
          {!file ? (
            <>
              <div className="mb-3 flex h-12 w-12 items-center justify-center rounded-full gradient-accent-bg text-xl text-white">
                ↑
              </div>
              <p className="text-sm font-medium">
                Click to choose a file, or drop one here
              </p>
              <p className="mt-1 text-xs text-zinc-500">.txt or .pdf</p>
            </>
          ) : (
            <div className="flex items-center gap-3 animate-fade-in-up">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl surface-muted text-lg">
                📄
              </div>
              <div className="text-left">
                <div className="font-medium">{file.name}</div>
                <div className="text-xs text-zinc-500">
                  {(file.size / 1024).toFixed(1)} KB · {checkFile(file) ? "can't be uploaded" : "ready to upload"}
                </div>
              </div>
            </div>
          )}
        </label>

        <div className="flex items-center gap-3">
          <button
            type="submit"
            disabled={!file || status === "uploading" || checkFile(file) !== null}
            className="gradient-accent-bg rounded-full px-5 py-2 text-sm font-medium text-white shadow-sm transition-transform hover:-translate-y-0.5 hover:shadow-md disabled:opacity-40 disabled:hover:translate-y-0 disabled:hover:shadow-sm focus-accent"
          >
            {status === "uploading" ? (
              <span className="flex items-center gap-2">
                <span className="typing-dot bg-white" style={{ background: "white" }} />
                <span className="typing-dot" style={{ background: "white", animationDelay: "200ms" }} />
                <span className="typing-dot" style={{ background: "white", animationDelay: "400ms" }} />
                <span className="ml-1">Uploading</span>
              </span>
            ) : (
              "Upload"
            )}
          </button>
          <Link href="/" className="text-sm text-zinc-500 hover:text-[color:var(--accent)]">
            Back to documents
          </Link>
        </div>
      </form>

      {result && (
        <div className="animate-fade-in-up mt-6 rounded-2xl border border-emerald-300/60 bg-emerald-50/80 p-4 text-sm text-emerald-800 dark:border-emerald-900/60 dark:bg-emerald-950/60 dark:text-emerald-300">
          <strong>Uploaded.</strong> {result.fileName} was split into {result.chunkCount} chunk
          {result.chunkCount === 1 ? "" : "s"} and embedded.{" "}
          <Link href="/" className="underline">
            View documents
          </Link>{" "}
          or{" "}
          <Link href="/chat" className="underline">
            ask a question
          </Link>
          .
        </div>
      )}

      {status === "uploading" && (
        <p className="mt-4 text-xs text-zinc-500" aria-live="polite">
          Splitting and embedding your file. Large PDFs can take up to a minute.
        </p>
      )}

      {error && (
        <div
          role="alert"
          className="animate-fade-in-up mt-6 rounded-2xl border border-red-300/60 bg-red-50/80 p-4 text-sm text-red-700 dark:border-red-900/60 dark:bg-red-950/60 dark:text-red-300"
        >
          <strong>{file && checkFile(file) ? "Can't upload this file." : "Upload failed."}</strong>
          <div className="mt-1">{error}</div>
          {canRetry && (
            <button
              type="submit"
              form="upload-form"
              className="mt-3 rounded-full border border-red-300 px-3 py-1 text-xs font-medium hover:bg-red-100 dark:border-red-800 dark:hover:bg-red-900/40"
            >
              Try again
            </button>
          )}
        </div>
      )}
    </section>
  );
}
