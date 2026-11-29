using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services.Enums;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services
{
    public class SightService : ISightService
    {

        private readonly ISightRepository _sightRepo;
        private readonly IFileService _fileService;
        private readonly SightMapper _sightMapper;

        private const int MaxQueryNumber = 100;
        public SightService(
            ISightRepository sightRepo,
            IFileService fileService,
            SightMapper sightMapper)
        {
            _sightRepo = sightRepo;
            _fileService = fileService;
            _sightMapper = sightMapper;
        }

        public async Task<SightResponseDto> CreateSightAsync(CreateSightDto createSightDto, IFormFile coverImage)
        {
            var coverImagePath = await _fileService.SaveImageAsync(coverImage, ImageType.Sight);

            var sight = _sightMapper.ToEntity(createSightDto);
            sight.CoverImagePath = coverImagePath;

            try
            {
                await _sightRepo.CreateSightAsync(sight);
            }
            catch
            {

                _fileService.DeleteImage(coverImagePath);
                throw;
            }

            return _sightMapper.ToResponseDto(sight);
        }

        public async Task UpdateSightAsync(int id, UpdateSightDto updateSightDto, IFormFile? coverImage = null)
        {
            var sight = await _sightRepo.GetSightByIdAsync(id);
            if (sight is null) throw new KeyNotFoundException($"Sight with ID {id} not found.");

            var oldImagePath = sight.CoverImagePath;
            string? newImagePath = null;

            if (coverImage is not null)
            {
                newImagePath = await _fileService.SaveImageAsync(coverImage, ImageType.Sight);
                sight.CoverImagePath = newImagePath;
            }

            _sightMapper.UpdateEntity(updateSightDto, sight);

            try
            {
                await _sightRepo.UpdateSightAsync(sight);
            }
            catch
            {
                if (newImagePath is not null) _fileService.DeleteImage(newImagePath);
                throw;
            }

            if (newImagePath is not null && !string.IsNullOrWhiteSpace(oldImagePath))
            {
                _fileService.DeleteImage(oldImagePath);
            }
        }

        public async Task DeleteSightByIdAsync(int id)
        {
            var sight = await _sightRepo.GetSightByIdAsync(id);
            if (sight is null)
            {
                throw new KeyNotFoundException($"Sight with ID {id} not found.");
            }
            var imagePaths = sight.SightImages
                .Select(image => image.ImagePath)
                .Append(sight.CoverImagePath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct()
                .ToList();

            await _sightRepo.DeleteSightAsync(sight);

            foreach (var imagePath in imagePaths)
            {
                _fileService.DeleteImage(imagePath);
            }
        }

        public async Task<SightResponseDto?> GetSightByIdAsync(int id, int? currentUserId = null)
        {
            var sight = await _sightRepo.GetSightByIdAsync(id);
            return sight is null ? null : _sightMapper.ToResponseDto(sight, currentUserId);
        }

        public async Task<IEnumerable<SightResponseDto>> GetAllSightsAsync(int? currentUserId = null)
        {
            var sights = await _sightRepo.GetAllSightsAsync();
            return sights.Select(s => _sightMapper.ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SightResponseDto>> GetTopSightsByLikesAsync(int count, int? currentUserId = null)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var sights = await _sightRepo.GetTopSightsByLikesAsync(count);
            return sights.Select(s => _sightMapper.ToResponseDto(s, currentUserId));
        }

        public async Task<IEnumerable<SightResponseDto>> GetLikedSightsByUserIdAsync(int userId)
        {
            var sights = await _sightRepo.GetLikedSightsByUserIdAsync(userId);
            return sights.Select(s => _sightMapper.ToResponseDto(s, userId));
        }

        public async Task<IEnumerable<SightResponseDto>> GetVisitedSightsByUserIdAsync(int userId)
        {
            var sights = await _sightRepo.GetVisitedSightsByUserIdAsync(userId);
            return sights.Select(s => _sightMapper.ToResponseDto(s, userId));
        }

        public async Task AddLikeAsync(int userId, int sightId)
        {
            var sight = await _sightRepo.GetSightByIdAsync(sightId);
            if (sight is null)
            {
                throw new KeyNotFoundException($"Sight with ID {sightId} not found.");
            }

            if (sight.SightLikes.Any(sl => sl.UserId == userId))
            {
                return;
            }

            await _sightRepo.AddLikeToSightAsync(userId, sightId);
        }

        public async Task RemoveLikeAsync(int userId, int sightId)
        {
            await _sightRepo.RemoveLikeFromSightAsync(userId, sightId);
        }

        public async Task AddVisitAsync(int userId, int sightId)
        {
            var sight = await _sightRepo.GetSightByIdAsync(sightId);
            if (sight is null)
            {
                throw new KeyNotFoundException($"Sight with ID {sightId} not found.");
            }

            if (sight.Visits.Any(v => v.UserId == userId))
            {
                return;
            }

            await _sightRepo.AddVisitAsync(userId, sightId);
        }

        public async Task RemoveVisitAsync(int userId, int sightId)
        {
            await _sightRepo.RemoveVisitAsync(userId, sightId);
        }
    }
}