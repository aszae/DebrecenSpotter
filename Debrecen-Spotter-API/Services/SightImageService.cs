using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Services.Enums;
using DebrecenSpotter.Api.Exceptions;

namespace DebrecenSpotter.Api.Services
{
    public class SightImageService : ISightImageService

    {
        private readonly ISightImageRepository _sightImageRepo;
        private readonly IFileService _fileService;
        private readonly SightImageMapper _sightImageMapper;
        private readonly ISightRepository _sightRepo;
        private readonly IUserRepository _userRepository;
        private const int MaxQueryNumber = 100;
        public SightImageService
        (
            ISightImageRepository sightImageRepo,
            IFileService fileService,
            SightImageMapper sightImageMapper,
            ISightRepository sightRepo,
            IUserRepository userRepository
        )
        {
            _sightImageRepo = sightImageRepo;
            _fileService = fileService;
            _sightImageMapper = sightImageMapper;
            _sightRepo = sightRepo;
            _userRepository = userRepository;
        }

        public async Task<SightImageResponseDto> UploadPictureAsync(int sightId, CreateSightImageDto createSightImageDto, IFormFile image, int currentUserId)
        {
            var sight = await _sightRepo.GetSightByIdAsync(sightId);
            if (sight is null)
            {
                throw new KeyNotFoundException($"Sight with ID {sightId} not found.");
            }
            var currentUser = await _userRepository.FindUserByIdAsync(currentUserId);
            if (currentUser is null)
            {
                throw new KeyNotFoundException($"User with ID {currentUserId} not found.");
            }

            var imagePath = await _fileService.SaveImageAsync(image, ImageType.Sight);

            var sightImage = new SightImage
            {
                SightId = sightId,
                UserId = currentUserId,
                ImagePath = imagePath,
                Description = createSightImageDto.Description,
                TimeOfCreation = DateTime.UtcNow
            };

            try
            {
                await _sightImageRepo.CreateSightImageAsync(sightImage);
            }
            catch
            {
                _fileService.DeleteImage(imagePath);
                throw;
            }

            return _sightImageMapper.ToResponseDto(sightImage);
        }
        public async Task DeletePictureAsync(int sightImageId, int currentUserId, bool isAdmin = false)
        {
            var sightImage = await _sightImageRepo.GetSightImageByIdAsync(sightImageId);
            if (sightImage is null)
            {
                throw new KeyNotFoundException($"Sight image with ID {sightImageId} not found.");
            }
            if (!isAdmin && sightImage.UserId != currentUserId)
            {
                throw new ForbiddenException("You are not allowed to delete this picture.");
            }

            await _sightImageRepo.DeleteSightImageAsync(sightImage);
            _fileService.DeleteImage(sightImage.ImagePath);
        }

        public async Task<IEnumerable<SightImageResponseDto>> GetAllPicturesBySightIdAsync(int sightId)
        {
            var sightImages = await _sightImageRepo.GetAllPicturesBySightIdAsync(sightId);
            return sightImages.Select(_sightImageMapper.ToResponseDto);
        }

        public async Task<IEnumerable<SightImageResponseDto>> GetLatestPicturesAsync(int count)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var sightImages = await _sightImageRepo.GetLatestPicturesAsync(count);
            return sightImages.Select(_sightImageMapper.ToResponseDto);
        }

        public async Task<IEnumerable<SightImageResponseDto>> GetLatestPicturesBySightIdAsync(int sightId, int count)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0)return [];
            var sightImages = await _sightImageRepo.GetLatestPicturesBySightIdAsync(sightId, count);
            return sightImages.Select(_sightImageMapper.ToResponseDto);
        }
    }
}