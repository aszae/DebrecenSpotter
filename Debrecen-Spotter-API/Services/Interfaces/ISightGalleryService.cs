using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface ISightGalleryService
    {
        Task<SightGalleryResponseDto> UploadPictureAsync(int sightId, IFormFile image);
        Task DeletePictureAsync(int pictureId);
        Task<IEnumerable<SightGalleryResponseDto>> GetAllPicturesBySightIdAsync(int sightId);
        Task<IEnumerable<SightGalleryResponseDto>> GetLatestPicturesAsync(int count);
        Task<IEnumerable<SightGalleryResponseDto>> GetLatestPicturesBySightIdAsync(int sightId, int count);
    }
}