using LW4.ApartmentBooking.DTOs.Apartments;
using LW4.ApartmentBooking.DTOs.Landlords;
using LW4.ApartmentBooking.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LW4.ApartmentBooking.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class LandlordsController : ApiControllerBase
    {
        private readonly ILandlordService _service;

        public LandlordsController(ILandlordService service)
        {
            _service = service;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<List<LandlordResponseDto>>> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<LandlordResponseDto>> GetById(string id)
        {
            return Ok(await _service.GetByIdAsync(id));
        }

        [HttpGet("{id}/apartments")]
        [AllowAnonymous]
        public async Task<ActionResult<List<ApartmentResponseDto>>> GetApartments(string id)
        {
            return Ok(await _service.GetApartmentsAsync(id));
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<LandlordResponseDto>> Create(CreateLandlordDto dto)
        {
            LandlordResponseDto created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<LandlordResponseDto>> Update(string id, UpdateLandlordDto dto)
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
