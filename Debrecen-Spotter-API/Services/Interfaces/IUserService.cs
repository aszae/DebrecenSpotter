using DebrecenSpotter.Shared.Dtos;

namespace DebrecenSpotter.Api.Services.Interfaces
{
    public interface IUserService
    {
        Task<UserResponseDto?> GetUserByIdAsync(int id);
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<IEnumerable<UserResponseDto>> GetTopUsersByReceivedLikesAsync(int count);
        Task UpdateUserNameAsync(int id, UpdateUserNameDto dto);
        Task UpdateUserPasswordAsync(int id, ChangePasswordDto dto);
        Task DeleteUserAsync(int id);
    }
}