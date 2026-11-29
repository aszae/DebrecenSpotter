using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface ISightImageService
    {
        Task<SightImageResponseDto> UploadPictureAsync(int sightId, CreateSightImageDto createSightImageDto, IFormFile image, int userId);
        Task DeletePictureAsync(int pictureId, int userId, bool isAdmin);
        Task<IEnumerable<SightImageResponseDto>> GetAllPicturesBySightIdAsync(int sightId);
        Task<IEnumerable<SightImageResponseDto>> GetLatestPicturesAsync(int count);
        Task<IEnumerable<SightImageResponseDto>> GetLatestPicturesBySightIdAsync(int sightId, int count);
    }
}