namespace AskYourNotes.Application.Abstractions;

// Raised by an IEmbeddingService / IAnswerService implementation when the AI
// provider (Gemini) can't be reached, times out, or rejects the call (quota,
// 5xx, bad key). The API maps it to 503 with a plain-language message instead
// of an empty 500, so the web app can tell "the AI is down, try again" apart
// from "you sent something wrong".
public sealed class AiProviderUnavailableException : Exception
{
    /// <summary>HTTP status the provider returned, if it answered at all.</summary>
    public int? ProviderStatusCode { get; }

    public AiProviderUnavailableException(string message, int? providerStatusCode = null, Exception? inner = null)
        : base(message, inner)
    {
        ProviderStatusCode = providerStatusCode;
    }
}
