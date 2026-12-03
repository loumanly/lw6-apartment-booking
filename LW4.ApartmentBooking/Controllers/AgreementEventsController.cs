using LW4.ApartmentBooking.Services.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    // ЛР9. Observer: підписані спостерігачі та результати їхньої роботи
    [Route("api/[controller]")]
    [Authorize]
    public class AgreementEventsController : ApiControllerBase
    {
        private readonly IAgreementEventService _service;

        public AgreementEventsController(IAgreementEventService service)
        {
            _service = service;
        }

        // Хто зараз підписаний на події угоди
        [HttpGet("observers")]
        public ActionResult<List<ObserverInfoDto>> GetObservers()
        {
            return Ok(_service.GetObservers());
        }

        // Журнал подій угоди (AuditTrailObserver)
        [HttpGet("agreement/{agreementId}")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<List<AgreementEventDto>>> GetByAgreement(string agreementId)
        {
            return Ok(await _service.GetByAgreementAsync(agreementId, CurrentUserId, IsAdmin));
        }

        // Статистика квартири (ApartmentStatsObserver)
        [HttpGet("apartment/{apartmentId}/stats")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApartmentStatsDto>> GetApartmentStats(string apartmentId)
        {
            return Ok(await _service.GetApartmentStatsAsync(apartmentId));
        }
    }
}
