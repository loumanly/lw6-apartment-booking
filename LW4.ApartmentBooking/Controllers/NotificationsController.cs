using LW4.ApartmentBooking.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    // ЛР8. Bridge: сповіщення гостю — тип повідомлення × канал доставки
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ApiControllerBase
    {
        private readonly INotificationService _service;

        public NotificationsController(INotificationService service)
        {
            _service = service;
        }

        // Доступні типи (абстракції) і канали (реалізації)
        [HttpGet("options")]
        public ActionResult<NotificationOptionsDto> GetOptions()
        {
            return Ok(_service.GetOptions());
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<NotificationDto>> Send(SendNotificationDto dto)
        {
            NotificationDto sent = await _service.SendAsync(dto, CurrentUserId, IsAdmin);
            return CreatedAtAction(nameof(GetByAgreement), new { agreementId = sent.AgreementId }, sent);
        }

        [HttpGet("agreement/{agreementId}")]
        public async Task<ActionResult<List<NotificationDto>>> GetByAgreement(string agreementId)
        {
            return Ok(await _service.GetByAgreementAsync(agreementId, CurrentUserId, IsAdmin));
        }
    }
}
