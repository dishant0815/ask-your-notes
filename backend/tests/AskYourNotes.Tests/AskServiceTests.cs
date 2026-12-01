using AskYourNotes.Application.Abstractions;
using AskYourNotes.Application.Asking;

namespace AskYourNotes.Tests;

// ADR-0006 (strict grounding): the model only ever sees retrieved chunks,
// every answer comes back with the chunks it was given as citations, and
// when retrieval finds nothing the app says so without calling the model.
public class AskServiceTests
{
    private static SourceChunk Chunk(string file, int ordinal, string snippet) =>
        new(Guid.NewGuid(), file, ordinal, snippet);

    [Fact]
    public async Task Says_not_found_and_skips_the_model_when_retrieval_is_empty()
    {
        var answers = new FakeAnswers();
        var service = new AskService(new FakeEmbeddings(), new FakeStore(), answers);

        var result = await service.AskAsync("What did we decide about pricing?");

        Assert.Equal("I couldn't find anything in your notes about that.", result.Answer);
        Assert.Empty(result.Sources);
        Assert.Equal(0, answers.Calls);
    }

    [Fact]
    public async Task Answers_only_from_retrieved_chunks_and_cites_each_one_in_order()
    {
        var retrieved = new[]
        {
            Chunk("standup-11-24.txt", 0, "Decision: ship v2 on Friday."),
            Chunk("roadmap.pdf", 3, "v2 scope: search + citations."),
        };
        var store = new FakeStore(retrieved);
        var answers = new FakeAnswers();
        var service = new AskService(new FakeEmbeddings(), store, answers);

        var result = await service.AskAsync("When does v2 ship?");

        Assert.Equal("Ship v2 on Friday [1].", result.Answer);
        Assert.Same(retrieved, answers.LastSources);
        Assert.Equal(
            retrieved.Select(c => (c.DocumentId, c.FileName, c.Ordinal, c.Snippet)),
            result.Sources.Select(c => (c.DocumentId, c.FileName, c.Ordinal, c.Snippet)));
    }

    [Theory]
    [InlineData("I couldn't find that in your notes.")]
    [InlineData("\"I couldn't find that in your notes.\"")]
    [InlineData("I couldn\u2019t find that in your notes")]
    [InlineData("  i couldn't find that in your notes.\n")]
    public async Task Returns_no_citations_when_the_model_says_the_answer_is_not_in_the_notes(string modelReply)
    {
        // Retrieval always returns the nearest chunks, even when none of them
        // answer the question. Listing them under a "not found" reply would
        // look like evidence for an answer that doesn't exist.
        var store = new FakeStore(Chunk("gym.txt", 2, "Squat 3x5 on Mondays."));
        var service = new AskService(new FakeEmbeddings(), store, new FakeAnswers(modelReply));

        var result = await service.AskAsync("What's my sister's birthday?");

        Assert.Equal(modelReply, result.Answer);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public async Task Keeps_citations_when_the_answer_only_mentions_missing_details()
    {
        // A partial answer that notes a gap is still grounded in the chunks.
        const string partial = "The demo is on Friday [1]. I couldn't find that in your notes for the venue.";
        var store = new FakeStore(Chunk("standup.txt", 0, "Demo on Friday."));
        var service = new AskService(new FakeEmbeddings(), store, new FakeAnswers(partial));

        var result = await service.AskAsync("When and where is the demo?");

        Assert.Single(result.Sources);
    }

    [Fact]
    public async Task Retrieves_the_top_five_chunks()
    {
        var store = new FakeStore(Chunk("a.txt", 0, "x"));
        await new AskService(new FakeEmbeddings(), store, new FakeAnswers()).AskAsync("q");
        Assert.Equal(5, store.LastTopK); // ADR-0005
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_an_empty_question_before_any_paid_call(string question)
    {
        var embeddings = new FakeEmbeddings();
        var answers = new FakeAnswers();
        var service = new AskService(embeddings, new FakeStore(), answers);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AskAsync(question));
        Assert.Equal(0, embeddings.Calls);
        Assert.Equal(0, answers.Calls);
    }
}
