using DebrecenSpotter.Shared.Dtos;
using DebrecenSpotter.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using DebrecenSpotter.Api.Data.Models;

namespace DebrecenSpotter.Api.Controllers
{   
    [ApiController]
    [Route("api/sights")]
    public class SightController : BaseApiController
    {
        private readonly ISightService _sightService;

        public SightController(ISightService sightService)
        {
            _sightService = sightService;
        }

        [HttpPost]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<ActionResult<SightResponseDto>> CreateSight([FromForm] CreateSightDto createSightDto, IFormFile image)
        {
            var sight = await _sightService.CreateSightAsync(createSightDto, image);
            return CreatedAtAction(nameof(GetSightById), new {id = sight.Id}, sight);
        }

        [HttpPost]
        [Route("{sightId}/likes")]
        public async Task<IActionResult> AddLike([FromRoute] int sightId)
        {
            await _sightService.AddLikeAsync(CurrentUserId, sightId);
            return NoContent();
        }

        [HttpPost]
        [Route("{sightId}/visits")]
        public async Task<IActionResult> AddVisit([FromRoute] int sightId)
        {
            await _sightService.AddVisitAsync(CurrentUserId, sightId);
            return NoContent();
        }

        [HttpGet]
        [Route("{id}")]
        public async Task<ActionResult<SightResponseDto>> GetSightById([FromRoute] int id)
        {
            var sight = await _sightService.GetSightByIdAsync(id, CurrentUserId);
            if (sight is null) return NotFound($"Sight with ID {id} not found.");
            return Ok(sight);
        }
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetAllSights()
        {
            var sights = await _sightService.GetAllSightsAsync(CurrentUserId);
            return Ok(sights);
        }

        [HttpGet]
        [Route("top")]
        public async Task<ActionResult<IEnumerable<SightResponseDto>>> GetTopSightsByLikes([FromQuery] int count = 10)
        {
            var topSightsByLikes = await _sightService.GetTopSightsByLikesAsync(count, CurrentUserId);
            return Ok(topSightsByLikes);
        }

        [HttpDelete]
        [Route("{id}")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> DeleteSightById([FromRoute] int id)
        {
            await _sightService.DeleteSightByIdAsync(id);
            return NoContent();
        }

        [HttpDelete]
        [Route("{sightId}/visits")]
        public async Task<IActionResult> RemoveVisit([FromRoute] int sightId)
        {
            await _sightService.RemoveVisitAsync(CurrentUserId, sightId);
            return NoContent();
        }

        [HttpDelete]
        [Route("{sightId}/likes")]
        public async Task<IActionResult> RemoveLike([FromRoute] int sightId)
        {
            await _sightService.RemoveLikeAsync(CurrentUserId, sightId);
            return NoContent();
        }

        [HttpPut]
        [Route("{id}")]
        [Authorize(Roles = nameof(UserRole.Admin))]
        public async Task<IActionResult> UpdateSight(int id, [FromForm] UpdateSightDto updateSightDto, IFormFile? image = null)
        {
            await _sightService.UpdateSightAsync(id, updateSightDto, image);
            return NoContent();
        }

    }
}