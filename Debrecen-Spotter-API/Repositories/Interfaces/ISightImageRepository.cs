using DebrecenSpotter.Api.Data.Models;

namespace DebrecenSpotter.Api.Repositories.Interfaces
{
    public interface ISightImageRepository
    {
        Task CreateSightImageAsync(SightImage sightImage);
        Task DeleteSightImageAsync(SightImage sightImage);
        Task DeleteSightImageByIdAsync(int sightId);
        Task UpdateSightImageAsync(SightImage sightImage);
        Task<SightImage?> GetSightImageByIdAsync(int sightId);
        Task<IEnumerable<SightImage>> GetAllPicturesBySightIdAsync(int sightId);
        Task<IEnumerable<SightImage>> GetLatestPicturesAsync(int count);
        Task<IEnumerable<SightImage>> GetLatestPicturesBySightIdAsync(int sightId, int count);
    }
}