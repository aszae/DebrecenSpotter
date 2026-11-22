using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class SightImageMapper
    {
        public partial SightImageResponseDto ToResponseDto(SightImage sightImage);

        public partial IEnumerable<SightImageResponseDto> ToResponseDtos(IEnumerable<SightImage> sightImages);
    }
}