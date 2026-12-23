using System.Text.Json;
using Refit;
using Shared.Models;

namespace Client.Services;

public static class ApiErrors
{
    /// <summary>
    /// Returns the <c>Error</c> text from a <see cref="GenerateIdeaResponse"/> error body,
    /// or the HTTP status text when the body has no such field.
    /// </summary>
    public static async Task<string> GetMessageAsync(ApiException ex)
    {
        if (!string.IsNullOrWhiteSpace(ex.Content))
        {
            try
            {
                var body = await ex.GetContentAsAsync<GenerateIdeaResponse>();
                if (!string.IsNullOrWhiteSpace(body?.Error))
                    return body.Error;
            }
            catch (JsonException)
            {
                // The body is not our JSON (for example an HTML error page). Use the status text below.
            }
        }

        return $"Server error {(int)ex.StatusCode} ({ex.ReasonPhrase ?? ex.StatusCode.ToString()}).";
    }
}
