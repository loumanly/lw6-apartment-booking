using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    [Route("api/[controller]")]
    [Authorize]   // усі дії з угодами — лише для автентифікованих
    public class RentalAgreementsController : ApiControllerBase
    {
        private readonly IRentalAgreementService _agreementService;
        private readonly IBookingService _bookingService;

        public RentalAgreementsController(IRentalAgreementService agreementService, IBookingService bookingService)
        {
            _agreementService = agreementService;
            _bookingService = bookingService;
        }

        // ---------- CRUD ----------
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<AgreementResponseDto>>> GetAll()
        {
            return Ok(await _agreementService.GetAllAsync());
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<AgreementResponseDto>>> GetMy()
        {
            return Ok(await _agreementService.GetByUserAsync(CurrentUserId));
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AgreementResponseDto>> GetById(string id)
        {
            return Ok(await _agreementService.GetByIdAsync(id, CurrentUserId, IsAdmin));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        public async Task<ActionResult<AgreementResponseDto>> Create(CreateAgreementDto dto)
        {
            AgreementResponseDto created = await _agreementService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AgreementResponseDto>> Update(string id, UpdateAgreementDto dto)
        {
            return Ok(await _agreementService.UpdateAsync(id, dto));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(string id)
        {
            await _agreementService.DeleteAsync(id);
            return NoContent();
        }

        // ---------- Бізнес-задача 1: створення заявки на бронювання ----------
        [HttpPost("booking")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AgreementResponseDto>> CreateBooking(CreateBookingDto dto)
        {
            AgreementResponseDto created = await _bookingService.CreateBookingAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // ---------- Бізнес-задача 2: розрахунок вартості та знижок ----------
        [HttpPost("{id}/calculate-price")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<PriceCalculationDto>> CalculatePrice(string id)
        {
            return Ok(await _bookingService.CalculatePriceAsync(id, CurrentUserId, IsAdmin));
        }

        // ---------- Підтвердження власником (адміністратором) ----------
        [HttpPost("{id}/confirm")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AgreementResponseDto>> Confirm(string id)
        {
            return Ok(await _bookingService.ConfirmBookingAsync(id));
        }

        // ---------- Бізнес-задача 3: скасування та політика повернення ----------
        [HttpPost("{id}/cancel")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CancellationResultDto>> Cancel(string id)
        {
            return Ok(await _bookingService.CancelBookingAsync(id, CurrentUserId, IsAdmin));
        }
    }
}
