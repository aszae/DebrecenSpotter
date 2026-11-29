using DebrecenSpotter.Shared.Dtos;
using DebrecenSpotter.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace DebrecenSpotter.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthenticationController : BaseApiController
    {
        private readonly IAuthenticationService _authenticationService;

        public AuthenticationController(IAuthenticationService authenticationService)
        {
            _authenticationService = authenticationService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthenticationResponseDto>> Register([FromBody] RegisterRequestDto registerRequestDto)
        {
            var response = await _authenticationService.RegisterAsync(registerRequestDto);
            return Ok(response);
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthenticationResponseDto>> Login([FromBody] LoginRequestDto loginRequestDto)
        {
            var response = await _authenticationService.LoginAsync(loginRequestDto);
            return Ok(response);
        }
    }
    
}