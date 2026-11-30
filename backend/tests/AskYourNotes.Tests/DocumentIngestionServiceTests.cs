using AskYourNotes.Application.Ingestion;
using AskYourNotes.Infrastructure.Chunking;

namespace AskYourNotes.Tests;

public class DocumentIngestionServiceTests
{
    [Fact]
    public async Task Rejects_a_file_with_no_extractable_text_without_embedding_or_saving()
    {
        var embeddings = new FakeEmbeddings();
        var store = new FakeStore();
        var service = new DocumentIngestionService(
            new FakeExtractor("   "), new SimpleTextChunker(), embeddings, store);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.IngestAsync(Stream.Null, "scan.pdf"));

        Assert.Contains("No extractable text in 'scan.pdf'", ex.Message);
        Assert.Equal(0, embeddings.Calls);
        Assert.Null(store.SavedChunks);
    }

    [Fact]
    public async Task Chunks_embeds_in_one_batch_and_saves_every_chunk()
    {
        var text = new string('n', 2500);
        var embeddings = new FakeEmbeddings();
        var store = new FakeStore();
        var service = new DocumentIngestionService(
            new FakeExtractor(text), new SimpleTextChunker(1000, 100), embeddings, store);

        var result = await service.IngestAsync(Stream.Null, "notes.txt");

        Assert.Equal("notes.txt", result.FileName);
        Assert.Equal(3, result.ChunkCount);
        Assert.Equal(3, store.SavedChunks!.Count);
        Assert.Equal(1, embeddings.Calls); // one batch call, not one per chunk
    }
}
