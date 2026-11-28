using Riok.Mapperly.Abstractions;
using DebrecenSpotter.Shared.Dtos;
using DebrecenSpotter.Api.Data.Models;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class AuthenticationMapper
    {
        [MapProperty(nameof(User.Id), nameof(AuthenticationResponseDto.UserId))]
        public partial AuthenticationResponseDto ToAuthenticationResponseDto(User user, string token, DateTime expiration);

        [MapperIgnoreSource(nameof(RegisterRequestDto.Password))]
        [MapperIgnoreSource(nameof(RegisterRequestDto.ConfirmPassword))]
        [MapperIgnoreTarget(nameof(User.Password))]
        public partial User ToUser(RegisterRequestDto registerRequestDto);
    }
}