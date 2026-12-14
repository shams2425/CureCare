
using DoctorService.BusinessLogicLayer.DTOs;
using DoctorService.BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;

namespace DoctorService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DoctorController : ControllerBase
    {
        private readonly IDoctorService _doctorService;

        public DoctorController(IDoctorService doctorService)
        {
            _doctorService = doctorService;
        }

        // Register a new doctor.
        [HttpPost("register")]
        public async Task<IActionResult> RegisterDoctor([FromBody] CreateDoctorDto doctorDto)
        {
            try
            {
                var doctor = await _doctorService.RegisterDoctorAsync(doctorDto);

                return CreatedAtAction(
                    nameof(GetDoctorById),
                    new { id = doctor.Id },
                    doctor);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Get doctor details using Doctor ID.
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetDoctorById(Guid id)
        {
            var doctor = await _doctorService.GetDoctorByIdAsync(id);

            if (doctor == null)
                return NotFound(new { message = "Doctor not found." });

            return Ok(doctor);
        }

        // Get doctor profile using AuthService User ID.
        [HttpGet("user/{userId:guid}")]
        public async Task<IActionResult> GetDoctorByUserId(Guid userId)
        {
            var doctor = await _doctorService.GetDoctorByUserIdAsync(userId);

            if (doctor == null)
                return NotFound(new { message = "Doctor not found." });

            return Ok(doctor);
        }

        // Get all doctors.
        [HttpGet]
        public async Task<IActionResult> GetAllDoctors()
        {
            var doctors = await _doctorService.GetAllDoctorsAsync();

            return Ok(doctors);
        }

        // Search doctors by name, specialization or city.
        [HttpGet("search")]
        public async Task<IActionResult> SearchDoctors([FromQuery] string? name, [FromQuery] string? specialization, [FromQuery] string? city)
        {
            try
            {
                var doctors = await _doctorService.SearchDoctorsAsync(
                    name, specialization, city);

                return Ok(doctors);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Update an existing doctor's profile.
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateDoctor(
            Guid id,
            [FromBody] UpdateDoctorDto doctorDto)
        {
            var doctor = await _doctorService.UpdateDoctorAsync(id, doctorDto);

            if (doctor == null)
                return NotFound(new { message = "Doctor not found." });

            return Ok(doctor);
        }

        // Update doctor's approval status.
        [HttpPut("{id:guid}/approval-status")]
        public async Task<IActionResult> UpdateApprovalStatus(
            Guid id,
            [FromQuery] string status)
        {
            try
            {
                var updated = await _doctorService.UpdateApprovalStatusAsync(
                    id, status);

                if (!updated)
                    return NotFound(new { message = "Doctor not found." });

                return Ok(new
                {
                    message = "Doctor approval status updated successfully."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
