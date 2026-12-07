using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace DebrecenSpotter.Client.Authentication;

public class JwtAuthenticationStateProvider(ILocalStorageService localStorage) : AuthenticationStateProvider
{
    private static readonly AuthenticationState Guest = new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await localStorage.GetItemAsStringAsync(AuthHeaderHandler.TokenKey);

        if (string.IsNullOrWhiteSpace(token))
        {
            return Guest;
        }

        token = token.Trim('"');
        var handler = new JwtSecurityTokenHandler();

        if (!handler.CanReadToken(token))
        {
            await localStorage.RemoveItemAsync(AuthHeaderHandler.TokenKey);
            return Guest;
        }

        JwtSecurityToken jwt;
        try
        {
            jwt = handler.ReadJwtToken(token);
        }
        catch (Exception exception) when (
            exception is ArgumentException or FormatException or JsonException or SecurityTokenException)
        {
            await localStorage.RemoveItemAsync(AuthHeaderHandler.TokenKey);
            return Guest;
        }

        if (jwt.ValidTo <= DateTime.UtcNow)
        {
            await localStorage.RemoveItemAsync(AuthHeaderHandler.TokenKey);
            return Guest;
        }

        var identity = new ClaimsIdentity(
            jwt.Claims,
            authenticationType: "jwt",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task MarkUserAsAuthenticatedAsync(string token)
    {
        await localStorage.SetItemAsStringAsync(AuthHeaderHandler.TokenKey, token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task MarkUserAsLoggedOutAsync()
    {
        await localStorage.RemoveItemAsync(AuthHeaderHandler.TokenKey);
        NotifyAuthenticationStateChanged(Task.FromResult(Guest));
    }
}