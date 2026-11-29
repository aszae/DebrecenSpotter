using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{
    [ApiController]
    [Route("api/spottings")]
    public class SpottingController : BaseApiController
    {
        private readonly ISpottingService _spottingService;

        public SpottingController(ISpottingService spottingService)
        {
            _spottingService = spottingService;
        }

        [HttpPost]
        public async Task<ActionResult<SpottingResponseDto>> CreateSpotting(
            [FromForm] CreateSpottingDto dto,
            IFormFile image)
        {
            var spotting = await _spottingService.CreateSpottingAsync(dto, image, CurrentUserId);
            return CreatedAtAction(nameof(GetSpottingById), new { id = spotting.Id }, spotting);
        }

        [HttpPost("{spottingId}/likes")]
        public async Task<IActionResult> AddLike([FromRoute] int spottingId)
        {
            await _spottingService.AddLikeAsync(CurrentUserId, spottingId);
            return NoContent();
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetAllSpottings()
        {
            var spottings = await _spottingService.GetAllSpottingsAsync(CurrentUserId);
            return Ok(spottings);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SpottingResponseDto>> GetSpottingById(
            [FromRoute] int id)
        {
            var spotting = await _spottingService.GetSpottingByIdAsync(id, CurrentUserId);
            if (spotting is null) return NotFound($"Spotting with ID {id} not found.");
            return Ok(spotting);
        }

        [HttpGet("top")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTopSpottingsByLikes(
            [FromQuery] int count = 10)
        {
            var spottings = await _spottingService.GetTopSpottingsByLikesAsync(count, CurrentUserId);
            return Ok(spottings);
        }

        [HttpGet("top/today")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTodaysTopSpottingsByLikes(
            [FromQuery] int count = 10)
        {
            var spottings = await _spottingService.GetTodaysTopSpottingsByLikesAsync(count, CurrentUserId);
            return Ok(spottings);
        }

        [HttpGet("recent")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetRecentSpottings(
            [FromQuery] int count = 10)
        {
            var spottings = await _spottingService.GetRecentSpottingsAsync(count, CurrentUserId);
            return Ok(spottings);
        }

        [HttpGet("today")]
        public async Task<ActionResult<IEnumerable<SpottingResponseDto>>> GetTodaysSpottings()
        {
            var spottings = await _spottingService.GetTodaysSpottingsAsync(CurrentUserId);
            return Ok(spottings);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSpotting([FromRoute] int id)
        {
            await _spottingService.DeleteSpottingAsync(id, CurrentUserId, IsAdmin);
            return NoContent();
        }

        [HttpDelete("{spottingId}/likes")]
        public async Task<IActionResult> RemoveLike([FromRoute] int spottingId)
        {
            await _spottingService.RemoveLikeAsync(CurrentUserId, spottingId);
            return NoContent();
        }
    }
}