using Refit;
using Shared.Models;

namespace Client.Services;

/// <summary>Typed HTTP client for the Server API. Refit generates the implementation.</summary>
public interface IApiClient
{
    [Get("/api/words")]
    Task<WordsResponse> GetWordsAsync(int count, string types, CancellationToken ct = default);

    /// <remarks>
    /// The server answers 400 with a <see cref="GenerateIdeaResponse"/> body when it fails.
    /// Refit then throws <see cref="ApiException"/>; use <see cref="ApiErrors.GetMessageAsync"/> to read the error.
    /// </remarks>
    [Post("/api/ideas/generate")]
    Task<GenerateIdeaResponse> GenerateIdeaAsync([Body] GenerateIdeaRequest request, CancellationToken ct = default);
}
