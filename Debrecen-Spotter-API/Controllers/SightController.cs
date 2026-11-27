using DebrecenSpotter.Shared.Dtos;
using DebrecenSpotter.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{   
    [ApiController]
    [Route("api/sights")]
    public class SightController : ControllerBase
    {
        private readonly ISightService _sightService;

        public SightController(ISightService sightService)
        {
            _sightService = sightService;
        }

        [HttpPost]
        public async Task<ActionResult<SightResponseDto>> CreateSight([FromForm] CreateSightDto createSightDto, IFormFile image)
        {
            var sight = await _sightService.CreateSightAsync(createSightDto, image);
            return CreatedAtAction(nameof(GetSightById), new {id = sight.Id}, sight);
        }

        [HttpPost]
        [Route("{sightId}/likes/{userId}")]
        public async Task<IActionResult> AddLike([FromRoute] int userId, [FromRoute] int sightId)
        {
            await _sightService.AddLikeAsync(userId, sightId);
            return NoContent();
        }

        [HttpPost]
        [Route("{sightId}/visits/{userId}")]
        public async Task<IActionResult> AddVisit([FromRoute] int userId, [FromRoute] int sightId)
        {
            await _sightService.AddVisitAsync(userId, sightId);
            return NoContent();
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<ActionResult<SightResponseDto>> GetSightById([FromRoute] int id, int? currentUserId = null)
        {
            var sight = await _sightService.GetSightByIdAsync(id, currentUserId);
            if (sight is null) return NotFound($"Sight with ID {id} not found.");
            return Ok(sight);
        }
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetAllSights(int? currentUserId = null)
        {
            var sights = await _sightService.GetAllSightsAsync(currentUserId);
            return Ok(sights);
        }

        [HttpGet]
        [Route("top")]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetTopSightsByLikes([FromQuery] int count = 10, int? currentUserId = null)
        {
            var topSightsByLikes = await _sightService.GetTopSightsByLikesAsync(count, currentUserId);
            return Ok(topSightsByLikes);
        }

        [HttpDelete]
        [Route("{id}")]
        public async Task<IActionResult> DeleteSightById([FromRoute] int id)
        {
            await _sightService.DeleteSightByIdAsync(id);
            return NoContent();
        }

        [HttpDelete]
        [Route("{sightId}/visits/{userId}")]
        public async Task<IActionResult> RemoveVisit([FromRoute] int userId, [FromRoute] int sightId)
        {
            await _sightService.RemoveVisitAsync(userId, sightId);
            return NoContent();
        }

        [HttpDelete]
        [Route("{sightId}/likes/{userId}")]
        public async Task<IActionResult> RemoveLike([FromRoute] int userId, [FromRoute] int sightId)
        {
            await _sightService.RemoveLikeAsync(userId, sightId);
            return NoContent();
        }

        [HttpPut]
        [Route("{id}")]
        public async Task<IActionResult> UpdateSight([FromRoute] int id, [FromForm] UpdateSightDto updateSightDto, IFormFile? image = null)
        {
            await _sightService.UpdateSightAsync(id, updateSightDto, image);
            return NoContent();
        }

    }
}