using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface IUserService
    {
        Task<UserResponseDto?> GetUserByIdAsync(int id);
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<IEnumerable<UserResponseDto>> GetTopUsersByReceivedLikesAsync(int count);
        Task UpdateUserNameAsync(int id, int currentUserId, UpdateUserNameDto updateUserNameDto, bool isAdmin);
        Task UpdateUserPasswordAsync(int id, int currentUserId, ChangePasswordDto updateUserPasswordDto);
        Task DeleteUserAsync(int id, int currentUserId, bool isAdmin);
    }
}