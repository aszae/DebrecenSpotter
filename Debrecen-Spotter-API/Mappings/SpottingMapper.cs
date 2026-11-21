using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class SpottingMapper
    {
        public partial Spotting ToEntity(CreateSpottingDto createSpottingDto);
        public partial void UpdateEntity(UpdateSpottingDto spottingDto, Spotting spotting);

        [MapProperty([nameof(Spotting.User), nameof(Spotting.User.UserName)], [nameof(SpottingResponseDto.UserName)])]
        [MapProperty([nameof(Spotting.SpottingLikes), nameof(Spotting.SpottingLikes.Count)], [nameof(SpottingResponseDto.LikesCount)])]
        [MapperIgnoreTarget(nameof(SpottingResponseDto.IsLikedByCurrentUser))]
        public partial SpottingResponseDto ToResponseDto(Spotting spotting);
    }
}