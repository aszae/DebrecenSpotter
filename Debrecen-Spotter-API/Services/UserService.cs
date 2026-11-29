using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using DebrecenSpotter.Api.Data.Models;
using DebrecenSpotter.Api.Exceptions;

namespace DebrecenSpotter.Api.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly UserMapper _userMapper;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IFileService _fileService;
        private const int MaxQueryNumber = 100;

        public UserService(IUserRepository userRepository, UserMapper userMapper, IPasswordHasher<User> passwordHasher, IFileService fileService)
        {
            _userRepository = userRepository;
            _userMapper = userMapper;
            _passwordHasher = passwordHasher;
            _fileService = fileService;
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(int id)
        {
            var user = await _userRepository.FindUserByIdAsync(id);
            return user is null ? null : _userMapper.ToResponseDto(user);
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllUsersAsync();
            return users.Select(_userMapper.ToResponseDto);
        }

        public async Task<IEnumerable<UserResponseDto>> GetTopUsersByReceivedLikesAsync(int count)
        {
            if (count > MaxQueryNumber) count = MaxQueryNumber;
            if (count <= 0) return [];
            var users = await _userRepository.GetTopUsersByReceivedLikesAsync(count);
            return users.Select(_userMapper.ToResponseDto);
        }

        public async Task UpdateUserNameAsync(int id, int currentUserId, UpdateUserNameDto updateUserNameDto, bool isAdmin = false)
        {
            if (id != currentUserId && !isAdmin)
            {
                throw new ForbiddenException("You are not allowed to update this user's username.");
            }

            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            var userWithSameUsername = await _userRepository.FindUserByNameAsync(updateUserNameDto.UserName);
            if (userWithSameUsername is not null && userWithSameUsername.Id != id)
            {
                throw new ConflictException($"Username '{updateUserNameDto.UserName}' is already in use.");
            }

            _userMapper.UpdateEntity(updateUserNameDto, user);
            await _userRepository.UpdateUserAsync(user);
        }

        public async Task UpdateUserPasswordAsync(int id, int currentUserId, ChangePasswordDto changePasswordDto)
        {
            if(id != currentUserId)
            {
                throw new ForbiddenException("You are not allowed to update this user's password.");
            }

            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(user, user.Password, changePasswordDto.CurrentPassword);
            if (passwordVerificationResult== PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedAccessException("Incorrect credentials.");
            }

            user.Password = _passwordHasher.HashPassword(user, changePasswordDto.NewPassword);
            await _userRepository.UpdateUserAsync(user);
        }

        public async Task DeleteUserAsync(int id, int currentUserId, bool isAdmin = false)
        {
            if (id != currentUserId && !isAdmin)
            {
                throw new ForbiddenException("You are not allowed to delete this user.");
            }
            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            var imagePaths = user.Spottings
                .Select(spotting => spotting.ImagePath)
                .Concat(user.SightImages.Select(image => image.ImagePath))
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct()
                .ToList();

            await _userRepository.DeleteUserAsync(user);

            foreach (var imagePath in imagePaths)
            {
                _fileService.DeleteImage(imagePath);
            }
        }
    }
}