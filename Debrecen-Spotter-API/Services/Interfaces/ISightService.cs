using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface ISightService
    {
        Task<SightResponseDto> CreateSightAsync(CreateSightDto createSightDto, IFormFile coverImage);
        Task UpdateSightAsync(int id, UpdateSightDto updateSightDto, IFormFile? coverImage = null);
        Task DeleteSightByIdAsync(int id);
        Task<SightResponseDto?> GetSightByIdAsync(int id, int? currentUserId = null);
        Task<IEnumerable<SightResponseDto>> GetAllSightsAsync(int? currentUserId = null);
        Task<IEnumerable<SightResponseDto>> GetTopSightsByLikesAsync(int count, int? currentUserId = null);
        Task<IEnumerable<SightResponseDto>> GetLikedSightsByUserIdAsync(int userId);
        Task<IEnumerable<SightResponseDto>> GetVisitedSightsByUserIdAsync(int userId);
        Task AddLikeAsync(int userId, int sightId);
        Task RemoveLikeAsync(int userId, int sightId);
        Task AddVisitAsync(int userId, int sightId);
        Task RemoveVisitAsync(int userId, int sightId);
    }
}