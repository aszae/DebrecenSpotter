using System.Net;
using System.Net.Http.Headers;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;

namespace DebrecenSpotter.Client.Authentication;

public class AuthHeaderHandler(
    ILocalStorageService localStorage,
    NavigationManager navigation) : DelegatingHandler
{
    public const string TokenKey = "authToken";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await localStorage.GetItemAsStringAsync(TokenKey, cancellationToken);
        token = token?.Trim('"');

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrWhiteSpace(token))
        {
            await localStorage.RemoveItemAsync(TokenKey, cancellationToken);
            navigation.NavigateTo("/login");
        }

        return response;
    }
}