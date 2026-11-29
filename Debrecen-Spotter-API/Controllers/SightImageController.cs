using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class SightImageController : BaseApiController
    {
        private readonly ISightImageService _sightImageService;

        public SightImageController(ISightImageService sightImageService)
        {
            _sightImageService = sightImageService;
        }

        [HttpPost("sights/{sightId}/images")]
        public async Task<ActionResult<SightImageResponseDto>> UploadPicture(
            [FromRoute] int sightId,
            [FromForm] CreateSightImageDto createSightImageDto,
            IFormFile image)
        {
            var createdImage = await _sightImageService.UploadPictureAsync(sightId, createSightImageDto, image, CurrentUserId);
            return StatusCode(StatusCodes.Status201Created, createdImage);
        }

        [HttpGet("sights/{sightId}/images")]
        public async Task<ActionResult<IEnumerable<SightImageResponseDto>>> GetAllPicturesBySightId([FromRoute] int sightId)
        {
            var images = await _sightImageService.GetAllPicturesBySightIdAsync(sightId);
            return Ok(images);
        }

        [HttpGet("sights/{sightId}/images/latest")]
        public async Task<ActionResult<IEnumerable<SightImageResponseDto>>> GetLatestPicturesBySightId(
            [FromRoute] int sightId,
            [FromQuery] int count = 10)
        {
            var images = await _sightImageService.GetLatestPicturesBySightIdAsync(sightId, count);
            return Ok(images);
        }

        [HttpGet("sight-images/latest")]
        public async Task<ActionResult<IEnumerable<SightImageResponseDto>>> GetLatestPictures([FromQuery] int count = 10)
        {
            var images = await _sightImageService.GetLatestPicturesAsync(count);
            return Ok(images);
        }

        [HttpDelete("sight-images/{sightImageId}")]
        public async Task<IActionResult> DeletePicture([FromRoute] int sightImageId)
        {
            await _sightImageService.DeletePictureAsync(sightImageId, CurrentUserId, IsAdmin);
            return NoContent();
        }
    }
}