using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface IAuthenticationService
    {
        Task<AuthenticationResponseDto> RegisterAsync(RegisterRequestDto registerRequestDto);
        Task<AuthenticationResponseDto> LoginAsync(LoginRequestDto loginRequestDto);
    }
}