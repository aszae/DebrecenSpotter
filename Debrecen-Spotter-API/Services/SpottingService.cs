using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services.Enums;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services
{
    public class SpottingService : ISpottingService
    {
        private readonly ISpottingRepository _spottingRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFileService _fileService;
        private readonly SpottingMapper _spottingMapper;
        private const int MaxQueryNumber = 100;

        public SpottingService(
            ISpottingRepository spottingRepository,
            IUserRepository userRepository,
            IFileService fileService,
            SpottingMapper spottingMapper)
        {
            _spottingRepository = spottingRepository;
            _userRepository = userRepository;
            _fileService = fileService;
            _spottingMapper = spottingMapper;
        }

        public async Task<SpottingResponseDto> CreateSpottingAsync(CreateSpottingDto dto, IFormFile image, int userId)
        {
            var user = await _userRepository.FindUserByIdAsync(userId);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {userId} not found.");
            }

            var imagePath = await _fileService.SaveImageAsync(image, ImageType.Spotting);
            var spotting = _spottingMapper.ToEntity(dto);
            spotting.UserId = userId;
            spotting.User = user;
            spotting.ImagePath = imagePath;
            spotting.TimeOfCreation = DateTime.UtcNow;

            try
            {
                await _spottingRepository.CreateSpottingAsync(spotting);
            }
            catch
            {
                _fileService.DeleteImage(imagePath);
                throw;
            }

            return ToResponseDto(spotting, userId);
        }

        public async Task DeleteSpottingAsync(int spottingId, int currentUserId, bool isAdmin = false)
        {
            var spotting = await _spottingRepository.GetSpottingByIdAsync(spottingId);
            if (spotting is null)
            {
                throw new KeyNotFoundException($"Spotting with ID {spottingId} not found.");
            }

            if (!isAdmin && spotting.UserId != currentUserId)
            {
                throw new ForbiddenException("You are not allowed to delete this spotting.");
            }

            await _spottingRepository.DeleteSpottingAsync(spotting);
            _fileService.DeleteImage(spotting.ImagePath);
        }

        public async Task<SpottingResponseDto?> GetSpottingByIdAsync(int id, int? currentUserId = null)
        {
            var spotting = await _spottingRepository.GetSpottingByIdAsync(id);
            return spotting is null ? null : ToResponseDto(spotting, currentUserId);
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetAllSpottingsAsync(int? currentUserId = null)
        {
            var spottings = await _spottingRepository.GetAllSpottingsAsync();
            return spottings.Select(s => ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetTopSpottingsByLikesAsync(int count, int? currentUserId = null)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var spottings = await _spottingRepository.GetTopSpottingsByLikesAsync(count);
            return spottings.Select(s => ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetTodaysTopSpottingsByLikesAsync(int count, int? currentUserId = null)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var spottings = await _spottingRepository.GetTodaysTopSpottingsByLikesAsync(count);
            return spottings.Select(s => ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetRecentSpottingsAsync(int count, int? currentUserId = null)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var spottings = await _spottingRepository.GetRecentSpottingsAsync(count);
            return spottings.Select(s => ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetTodaysSpottingsAsync(int? currentUserId = null)
        {
            var spottings = await _spottingRepository.GetTodaysSpottingsAsync();
            return spottings.Select(s => ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetSpottingsByUserIdAsync(int userId)
        {
            var spottings = await _spottingRepository.GetSpottingsByUserIdAsync(userId);
            return spottings.Select(_spottingMapper.ToResponseDto);
        }

        public async Task<IEnumerable<SpottingResponseDto>> GetLikedSpottingsByUserIdAsync(int userId)
        {
            var spottings = await _spottingRepository.GetLikedSpottingsByUserIdAsync(userId);
            return spottings.Select(s => ToResponseDto(s, userId));
        }

        public async Task AddLikeAsync(int userId, int spottingId)
        {
            var spotting = await _spottingRepository.GetSpottingByIdAsync(spottingId);
            if (spotting is null)
            {
                throw new KeyNotFoundException($"Spotting with ID {spottingId} not found.");
            }

            if (spotting.SpottingLikes.Any(like => like.UserId == userId))
            {
                return;
            }

            await _spottingRepository.AddLikeToSpottingAsync(userId, spottingId);
        }

        public async Task RemoveLikeAsync(int userId, int spottingId)
        {
            await _spottingRepository.RemoveLikeFromSpottingAsync(userId, spottingId);
        }

        private SpottingResponseDto ToResponseDto(Spotting spotting, int? currentUserId)
        {
            var dto = _spottingMapper.ToResponseDto(spotting);
            dto.IsLikedByCurrentUser = currentUserId.HasValue
                && spotting.SpottingLikes.Any(like => like.UserId == currentUserId.Value);
            return dto;
        }
    }
}