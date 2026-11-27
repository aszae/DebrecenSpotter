using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{
    [ApiController]
    [Route("api/spottings")]
    public class SpottingController : ControllerBase
    {
        private readonly ISpottingService _spottingService;

        public SpottingController(ISpottingService spottingService)
        {
            _spottingService = spottingService;
        }

        [HttpPost]
        public async Task<ActionResult<SpottingResponseDto>> CreateSpotting(
            [FromForm] CreateSpottingDto dto,
            IFormFile image,
            [FromForm] int userId)
        {
            var spotting = await _spottingService.CreateSpottingAsync(dto, image, userId);
            return CreatedAtAction(nameof(GetSpottingById), new { id = spotting.Id }, spotting);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetAllSpottings([FromQuery] int? currentUserId = null)
        {
            var spottings = await _spottingService.GetAllSpottingsAsync(currentUserId);
            return Ok(spottings);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SpottingResponseDto>> GetSpottingById(
            [FromRoute] int id,
            [FromQuery] int? currentUserId = null)
        {
            var spotting = await _spottingService.GetSpottingByIdAsync(id, currentUserId);
            if (spotting is null) return NotFound($"Spotting with ID {id} not found.");
            return Ok(spotting);
        }

        [HttpGet("top")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTopSpottingsByLikes(
            [FromQuery] int count = 10,
            [FromQuery] int? currentUserId = null)
        {
            var spottings = await _spottingService.GetTopSpottingsByLikesAsync(count, currentUserId);
            return Ok(spottings);
        }

        [HttpGet("top/today")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTodaysTopSpottingsByLikes(
            [FromQuery] int count = 10,
            [FromQuery] int? currentUserId = null)
        {
            var spottings = await _spottingService.GetTodaysTopSpottingsByLikesAsync(count, currentUserId);
            return Ok(spottings);
        }

        [HttpGet("recent")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetRecentSpottings(
            [FromQuery] int count = 10,
            [FromQuery] int? currentUserId = null)
        {
            var spottings = await _spottingService.GetRecentSpottingsAsync(count, currentUserId);
            return Ok(spottings);
        }

        [HttpGet("today")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTodaysSpottings([FromQuery] int? currentUserId = null)
        {
            var spottings = await _spottingService.GetTodaysSpottingsAsync(currentUserId);
            return Ok(spottings);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSpotting(
            [FromRoute] int id,
            [FromQuery] int currentUserId,
            [FromQuery] bool isAdmin = false)
        {
            await _spottingService.DeleteSpottingAsync(id, currentUserId, isAdmin);
            return NoContent();
        }

        [HttpPost("{spottingId}/likes/{userId}")]
        public async Task<IActionResult> AddLike([FromRoute] int spottingId, [FromRoute] int userId)
        {
            await _spottingService.AddLikeAsync(userId, spottingId);
            return NoContent();
        }

        [HttpDelete("{spottingId}/likes/{userId}")]
        public async Task<IActionResult> RemoveLike([FromRoute] int spottingId, [FromRoute] int userId)
        {
            await _spottingService.RemoveLikeAsync(userId, spottingId);
            return NoContent();
        }
    }
}