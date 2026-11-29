using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UserController : BaseApiController
    {
        private readonly IUserService _userService;
        private readonly ISightService _sightService;
        private readonly ISpottingService _spottingService;

        public UserController(
            IUserService userService,
            ISightService sightService,
            ISpottingService spottingService)
        {
            _userService = userService;
            _sightService = sightService;
            _spottingService = spottingService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserResponseDto>> GetUserById([FromRoute] int id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            if (user is null) return NotFound($"User with ID {id} not found.");
            return Ok(user);
        }

        [HttpGet("top")]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetTopUsersByReceivedLikes([FromQuery] int count = 10)
        {
            var topUsers = await _userService.GetTopUsersByReceivedLikesAsync(count);
            return Ok(topUsers);
        }

        [HttpGet("{userId}/liked-sights")]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetLikedSightsByUserId([FromRoute] int userId)
        {
            var likedSights = await _sightService.GetLikedSightsByUserIdAsync(userId);
            return Ok(likedSights);
        }

        [HttpGet("{userId}/visited-sights")]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetVisitedSightsByUserId([FromRoute] int userId)
        {
            var visitedSights = await _sightService.GetVisitedSightsByUserIdAsync(userId);
            return Ok(visitedSights);
        }

        [HttpGet("{userId}/spottings")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetSpottingsByUserId([FromRoute] int userId)
        {
            var spottings = await _spottingService.GetSpottingsByUserIdAsync(userId);
            return Ok(spottings);
        }

        [HttpGet("{userId}/liked-spottings")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetLikedSpottingsByUserId([FromRoute] int userId)
        {
            var likedSpottings = await _spottingService.GetLikedSpottingsByUserIdAsync(userId);
            return Ok(likedSpottings);
        }

        [HttpPatch("{id}/username")]
        public async Task<IActionResult> UpdateUserName(int id, [FromBody] UpdateUserNameDto updateUserNameDto)
        {
            await _userService.UpdateUserNameAsync(id, CurrentUserId, updateUserNameDto, IsAdmin);
            return NoContent();
        }

        [HttpPatch("{id}/password")]
        public async Task<IActionResult> UpdateUserPassword(int id, [FromBody] ChangePasswordDto changePasswordDto)
        {
            await _userService.UpdateUserPasswordAsync(id, CurrentUserId, changePasswordDto);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser([FromRoute] int id)
        {
            await _userService.DeleteUserAsync(id, CurrentUserId, IsAdmin);
            return NoContent();
        }
    }
}