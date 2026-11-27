using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly UserMapper _userMapper;
        private const int MaxQueryNumber = 100;

        public UserService(IUserRepository userRepository, UserMapper userMapper)
        {
            _userRepository = userRepository;
            _userMapper = userMapper;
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

        public async Task UpdateUserNameAsync(int id, UpdateUserNameDto dto)
        {
            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            var existingUser = await _userRepository.FindUserByNameAsync(dto.UserName);
            if (existingUser is not null && existingUser.Id != id)
            {
                throw new InvalidOperationException($"Username '{dto.UserName}' is already in use.");
            }

            _userMapper.UpdateEntity(dto, user);
            await _userRepository.UpdateUserAsync(user);
        }

        public async Task UpdateUserPasswordAsync(int id, ChangePasswordDto dto)
        {
            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            if (!string.Equals(user.Password, dto.CurrentPassword, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("The current password is incorrect.");
            }

            user.Password = dto.NewPassword;
            await _userRepository.UpdateUserAsync(user);
        }

        public async Task DeleteUserAsync(int id)
        {
            var user = await _userRepository.FindUserByIdAsync(id);
            if (user is null)
            {
                throw new KeyNotFoundException($"User with ID {id} not found.");
            }

            await _userRepository.DeleteUserAsync(user);
        }
    }
}