using System.Security.Claims;
using LW4.ApartmentBooking.Models;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    // Спільна база контролерів: дані поточного користувача з JWT
    [ApiController]
    [Produces("application/json")]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
        protected bool IsAdmin => User.IsInRole(nameof(UserRole.Admin));
    }
}
