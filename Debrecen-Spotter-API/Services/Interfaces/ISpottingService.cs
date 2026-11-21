using DebrecenSpotter.Shared.Dtos
using Microsoft.AspNetCore.Http;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface ISpottingService
    {
        Task<SpottingResponseDto> CreateSpottingAsync(CreateSpottingDto dto, IFormFile image, int userId);
        Task DeleteSpottingAsync(int spottingId, int currentUserId, bool isAdmin = false);
        Task<SpottingResponseDto?> GetSpottingByIdAsync(int id, int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetAllSpottingsAsync(int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetTopSpottingsByLikesAsync(int count, int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetTodaysTopSpottingsByLikesAsync(int count, int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetRecentSpottingsAsync(int count, int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetTodaysSpottingsAsync(int? currentUserId = null);
        Task<IEnumerable<SpottingResponseDto>> GetSpottingsByUserIdAsync(int userId);
        Task<IEnumerable<SpottingResponseDto>> GetLikedSpottingsByUserIdAsync(int userId);
        Task AddLikeAsync(int userId, int spottingId);
        Task RemoveLikeAsync(int userId, int spottingId);
    }
}