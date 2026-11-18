using LW4.ApartmentBooking.DTOs.Agreements;
using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ApartmentsController : ApiControllerBase
    {
        private readonly IApartmentService _service;
        private readonly IBookingService _bookingService;

        public ApartmentsController(IApartmentService service, IBookingService bookingService)
        {
            _service = service;
            _bookingService = bookingService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<ApartmentResponseDto>>> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApartmentResponseDto>> GetById(string id)
        {
            return Ok(await _service.GetByIdAsync(id));
        }

        // Бізнес-задача 2 (попередній розрахунок для гостя, без збереження)
        [HttpGet("{id}/price")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PriceCalculationDto>> GetPriceQuote(string id,
            [FromQuery] DateTime checkIn, [FromQuery] DateTime checkOut)
        {
            return Ok(await _bookingService.GetPriceQuoteAsync(id, checkIn, checkOut));
        }

        // ЛР5. Аналітика бронювань квартири (Admin)
        [HttpGet("{id}/statistics")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BookingStatisticsDto>> GetStatistics(string id)
        {
            return Ok(await _bookingService.GetStatisticsAsync(id));
        }

        // ЛР5. Дохід за місяць (Admin)
        [HttpGet("{id}/revenue")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<decimal>> GetMonthlyRevenue(string id, [FromQuery] int year, [FromQuery] int month)
        {
            return Ok(await _bookingService.GetMonthlyRevenueAsync(id, year, month));
        }

        [HttpGet("{id}/agreements")]
        public async Task<ActionResult<List<AgreementResponseDto>>> GetAgreements(string id)
        {
            return Ok(await _service.GetAgreementsAsync(id));
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApartmentResponseDto>> Create(CreateApartmentDto dto)
        {
            ApartmentResponseDto created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApartmentResponseDto>> Update(string id, UpdateApartmentDto dto)
        {
            return Ok(await _service.UpdateAsync(id, dto));
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(string id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
