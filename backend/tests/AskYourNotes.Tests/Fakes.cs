using AskYourNotes.Application.Abstractions;
using AskYourNotes.Domain;

namespace AskYourNotes.Tests;

// Hand-written fakes: the services under test only see these contracts, so
// no Postgres, Gemini or network is needed.

internal sealed class FakeEmbeddings : IEmbeddingService
{
    public int Calls { get; private set; }

    public Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(new[] { 0.1f, 0.2f, 0.3f });
    }

    public Task<IReadOnlyList<float[]>> EmbedManyAsync(IReadOnlyList<string> texts, CancellationToken ct = default)
    {
        Calls++;
        IReadOnlyList<float[]> vectors = texts.Select(_ => new[] { 0.1f, 0.2f, 0.3f }).ToList();
        return Task.FromResult(vectors);
    }
}

internal sealed class FakeStore : IDocumentStore
{
    private readonly IReadOnlyList<SourceChunk> _searchResults;

    public FakeStore(params SourceChunk[] searchResults) => _searchResults = searchResults;

    public int? LastTopK { get; private set; }
    public IReadOnlyList<string>? SavedChunks { get; private set; }

    public Task<Document> SaveDocumentAsync(
        string fileName,
        IReadOnlyList<string> chunkTexts,
        IReadOnlyList<float[]> chunkEmbeddings,
        CancellationToken ct = default)
    {
        SavedChunks = chunkTexts;
        return Task.FromResult(new Document { Id = Guid.NewGuid(), FileName = fileName, UploadedAtUtc = DateTime.UtcNow });
    }

    public Task<IReadOnlyList<SourceChunk>> SearchAsync(float[] queryEmbedding, int topK, CancellationToken ct = default)
    {
        LastTopK = topK;
        return Task.FromResult(_searchResults);
    }

    public Task<IReadOnlyList<Document>> ListDocumentsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Document>>(Array.Empty<Document>());
}

internal sealed class FakeAnswers : IAnswerService
{
    private readonly string _answer;

    public FakeAnswers(string answer = "Ship v2 on Friday [1].") => _answer = answer;

    public int Calls { get; private set; }
    public IReadOnlyList<SourceChunk>? LastSources { get; private set; }

    public Task<string> AnswerAsync(string question, IReadOnlyList<SourceChunk> sources, CancellationToken ct = default)
    {
        Calls++;
        LastSources = sources;
        return Task.FromResult(_answer);
    }
}

internal sealed class FakeExtractor : IDocumentTextExtractor
{
    private readonly string _text;
    public FakeExtractor(string text) => _text = text;
    public string Extract(Stream content, string fileName) => _text;
}
