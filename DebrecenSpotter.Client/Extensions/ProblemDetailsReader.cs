using System.Net.Http.Json;
using System.Text.Json;

namespace DebrecenSpotter.Client.Extensions;

public static class ProblemDetailsReader
{
    public static async Task<string> ReadErrorMessageAsync(
        this HttpResponseMessage response,
        string fallback = "An unexpected error occurred.")
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>();

            if (!string.IsNullOrWhiteSpace(problem?.Detail))
                return problem.Detail;

            var validationError = problem?.Errors?.Values.SelectMany(errors => errors).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(validationError))
                return validationError;

            if (!string.IsNullOrWhiteSpace(problem?.Title))
                return problem.Title;
        }
        catch (JsonException)
        {
            // Use the fallback for malformed error payloads.
        }

        return fallback;
    }

    private sealed class ProblemDetailsDto
    {
        public string? Title { get; set; }
        public string? Detail { get; set; }
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}