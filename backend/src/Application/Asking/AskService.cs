using AskYourNotes.Application.Abstractions;

namespace AskYourNotes.Application.Asking;

// DTO returned to /ask callers. "Citation" mirrors SourceChunk but is the
// stable API contract -- if SourceChunk gains internal fields, this stays clean.
public record Citation(Guid DocumentId, string FileName, int Ordinal, string Snippet);

public record AskResult(string Answer, IReadOnlyList<Citation> Sources);

// Orchestrates the /ask pipeline:
//   question -> embed -> top-k retrieve -> answer with strict grounding.
public class AskService
{
    private const int TopK = 5; // ADR-0005

    private readonly IEmbeddingService _embeddings;
    private readonly IDocumentStore _store;
    private readonly IAnswerService _answers;

    public AskService(
        IEmbeddingService embeddings,
        IDocumentStore store,
        IAnswerService answers)
    {
        _embeddings = embeddings;
        _store = store;
        _answers = answers;
    }

    public async Task<AskResult> AskAsync(string question, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(question))
            throw new ArgumentException("Question is empty.", nameof(question));

        // 1. Embed the question (3072 floats).
        var queryVec = await _embeddings.EmbedAsync(question, ct);

        // 2. Pull the top-5 nearest chunks by cosine distance (raw SQL via pgvector).
        var sources = await _store.SearchAsync(queryVec, TopK, ct);

        // 3. If retrieval found nothing, short-circuit honestly (ADR-0006).
        if (sources.Count == 0)
        {
            return new AskResult(
                "I couldn't find anything in your notes about that.",
                Array.Empty<Citation>());
        }

        // 4. Ask the LLM to answer using only those chunks.
        var answer = await _answers.AnswerAsync(question, sources, ct);

        // 5. The model read the chunks and said the answer isn't there. Citing
        //    them anyway would show "5 sources" under "I couldn't find that",
        //    which reads as evidence for an answer that doesn't exist.
        if (IsNotFoundAnswer(answer))
            return new AskResult(answer, Array.Empty<Citation>());

        var citations = sources
            .Select(s => new Citation(s.DocumentId, s.FileName, s.Ordinal, s.Snippet))
            .ToList();

        return new AskResult(answer, citations);
    }

    // The grounding prompt (ADR-0006) tells the model to reply exactly
    // "I couldn't find that in your notes." Models drift on punctuation,
    // quotes and apostrophes, so compare a normalised form.
    private static bool IsNotFoundAnswer(string answer)
    {
        var normalised = answer
            .Trim()
            .Trim('"', '\u201C', '\u201D', '\'')
            .TrimEnd('.', '!')
            .Replace('\u2019', '\'')
            .Trim();
        return string.Equals(normalised, "I couldn't find that in your notes", StringComparison.OrdinalIgnoreCase);
    }
}
