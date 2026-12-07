using System.Net.Http.Json;
using System.Text.Json;
using DebrecenSpotter.Client.Extensions;
using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Client.Authentication;

public sealed class AuthenticationApiClient(HttpClient http)
{
    public Task<AuthenticationResponseDto> LoginAsync(LoginRequestDto request) =>
        SendAsync("api/auth/login", request, "Invalid username or password.");

    public Task<AuthenticationResponseDto> RegisterAsync(RegisterRequestDto request) =>
        SendAsync("api/auth/register", request, "Registration failed.");

    private async Task<AuthenticationResponseDto> SendAsync<TRequest>(
        string endpoint,
        TRequest request,
        string fallbackMessage)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(endpoint, request);
            if (!response.IsSuccessStatusCode)
            {
                throw new AuthenticationApiException(
                    await response.ReadErrorMessageAsync(fallbackMessage));
            }

            var result = await response.Content.ReadFromJsonAsync<AuthenticationResponseDto>();
            if (result is null || string.IsNullOrWhiteSpace(result.Token))
            {
                throw new JsonException("The authentication response did not contain a token.");
            }

            return result;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            throw new AuthenticationApiException("Could not connect to the server.", exception);
        }
        catch (JsonException exception)
        {
            throw new AuthenticationApiException("The server returned an invalid response.", exception);
        }
    }
}

public sealed class AuthenticationApiException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
}
