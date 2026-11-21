using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class UserMapper
    {
        public partial void UpdateEntity(UpdateUserNameDto updateUserNameDto, User user);

        public partial UserResponseDto ToResponseDto(User user);
    }
}