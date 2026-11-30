using AskYourNotes.Infrastructure.Chunking;

namespace AskYourNotes.Tests;

// ADR-0005: ~1000-char chunks with ~100-char overlap. These tests pin the
// behaviour retrieval depends on: no text lost, overlap where promised, and
// no empty or duplicate tail chunks.
public class SimpleTextChunkerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   \n\t  ")]
    public void Blank_text_produces_no_chunks(string text)
    {
        Assert.Empty(new SimpleTextChunker().Chunk(text));
    }

    [Fact]
    public void Short_text_is_one_trimmed_chunk()
    {
        var chunks = new SimpleTextChunker().Chunk("  Meeting notes: ship v2 on Friday.  ");
        Assert.Single(chunks);
        Assert.Equal("Meeting notes: ship v2 on Friday.", chunks[0]);
    }

    [Fact]
    public void Long_text_is_split_with_the_configured_overlap()
    {
        var text = Sample(2500);
        var chunks = new SimpleTextChunker(chunkSize: 1000, overlap: 100).Chunk(text);

        Assert.Equal(3, chunks.Count);                 // starts at 0, 900, 1800
        Assert.Equal(1000, chunks[0].Length);
        Assert.Equal(1000, chunks[1].Length);
        Assert.Equal(700, chunks[2].Length);
        for (int i = 1; i < chunks.Count; i++)
        {
            // The last 100 chars of one chunk open the next, so a sentence cut
            // at a boundary is still whole in at least one chunk.
            Assert.Equal(chunks[i - 1][^100..], chunks[i][..100]);
        }
    }

    [Fact]
    public void Chunks_reassemble_to_the_original_text()
    {
        var text = Sample(5321);
        var chunks = new SimpleTextChunker(chunkSize: 1000, overlap: 100).Chunk(text);

        var rebuilt = chunks[0] + string.Concat(chunks.Skip(1).Select(c => c[100..]));
        Assert.Equal(text, rebuilt);
    }

    [Fact]
    public void No_tail_chunk_when_the_last_window_reaches_the_end()
    {
        // 1900 chars: windows [0,1000) and [900,1900) cover everything.
        var chunks = new SimpleTextChunker(chunkSize: 1000, overlap: 100).Chunk(Sample(1900));
        Assert.Equal(2, chunks.Count);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, -1)]
    [InlineData(100, 100)]
    public void Invalid_settings_are_rejected(int chunkSize, int overlap)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SimpleTextChunker(chunkSize, overlap));
    }

    // Non-repeating text so a misplaced boundary can't pass by coincidence.
    private static string Sample(int length) =>
        string.Concat(Enumerable.Range(0, length).Select(i => (char)('a' + (i * 7 + i / 26) % 26)));
}
