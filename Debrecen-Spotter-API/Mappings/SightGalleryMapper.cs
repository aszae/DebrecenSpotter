using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Shared.Dtos;
using Riok.Mapperly.Abstractions;

namespace DebrecenSpotter.Api.Mappings
{
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public partial class SightGalleryMapper
    {
        public partial SightGalleryResponseDto ToResponseDto(SightGallery sightGallery);

        public partial IEnumerable<SightGalleryResponseDto> ToResponseDtos(IEnumerable<SightGallery> sightGalleries);
    }
}