using System.Security.Claims;
using DebrecenSpotter.Api.Data.Models;
using Microsoft.AspNetCore.Mvc;

namespace DebrecenSpotter.Api.Controllers
{
    public abstract class BaseApiController : ControllerBase
    {
        protected int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException("User ID claim is missing!"));

        protected bool IsAdmin => User.IsInRole(nameof(UserRole.Admin));
    }
}