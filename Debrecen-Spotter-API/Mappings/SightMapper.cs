using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class SightMapper
    {
        public partial Sight ToEntity(CreateSightDto createSightDto);

        public partial void UpdateEntity(UpdateSightDto updateSightDto, Sight sight);

        [MapProperty([nameof(Sight.SightLikes), nameof(Sight.SightLikes.Count)], [nameof(SightResponseDto.LikesCount)])]
        [MapProperty([nameof(Sight.Visits), nameof(Sight.Visits.Count)], [nameof(SightResponseDto.VisitsCount)])]
        [MapperIgnoreTarget(nameof(SightResponseDto.IsLikedByCurrentUser))]
        [MapperIgnoreTarget(nameof(SightResponseDto.IsVisitedByCurrentUser))]
        public partial SightResponseDto MapToResponseDto(Sight sight);
        public SightResponseDto ToResponseDto(Sight sight, int? currentUserId = null)
        {
            var dto = MapToResponseDto(sight);

            if (currentUserId.HasValue)
            {
                dto.IsVisitedByCurrentUser = sight.Visits.Any(v => v.UserId == currentUserId.Value);
                dto.IsLikedByCurrentUser = sight.SightLikes.Any(l => l.UserId == currentUserId.Value);
            }

            return dto;
        }
    }
}