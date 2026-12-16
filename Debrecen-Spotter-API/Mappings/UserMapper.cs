using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class UserMapper
    {
        public partial void UpdateEntity(UpdateUserNameDto updateUserNameDto, User user);

        [MapProperty(nameof(User.Spottings), nameof(UserResponseDto.TotalReceivedLikes), Use = nameof(CountReceivedLikes))]
        public partial UserResponseDto ToResponseDto(User user);

        private static int CountReceivedLikes(ICollection<Spotting> spottings) =>
            spottings.Sum(s => s.SpottingLikes.Count);
    }
}