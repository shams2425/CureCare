
using DoctorService.API.Services;
using DoctorService.BusinessLogicLayer.DTOs;
using DoctorService.BusinessLogicLayer.ServiceContracts;
using Microsoft.AspNetCore.Mvc;

namespace DoctorService.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DoctorController : ControllerBase
{
    private readonly IDoctorService _doctorService;
    private readonly AuthServiceClient _authServiceClient;

    public DoctorController(
        IDoctorService doctorService,
        AuthServiceClient authServiceClient)
    {
        _doctorService = doctorService;
        _authServiceClient = authServiceClient;
    }

    // Register account through AuthService and create Doctor profile.
    [HttpPost("register")]
    public async Task<IActionResult> RegisterDoctor(
        [FromBody] DoctorRegistrationRequestDto request)
    {
        try
        {
            // Step 1: Register or verify account through AuthService.
            var authResponse =
                await _authServiceClient.RegisterDoctorAsync(
                    new AuthRegisterDoctorRequestDto
                    {
                        FullName = request.FullName,
                        Email = request.Email,
                        Password = request.Password
                    });

            // Step 2: Prepare Doctor profile with AuthService UserId.
            var doctorDto = new CreateDoctorDto
            {
                UserId = authResponse.UserId,
                FullName = request.FullName!,
                Email = request.Email!,
                PhoneNumber = request.PhoneNumber!,
                Qualification = request.Qualification!,
                Specialization = request.Specialization!,
                ExperienceYears = request.ExperienceYears,
                ConsultationFee = request.ConsultationFee,
                City = request.City!,
                ProfileImageUrl = request.ProfileImageUrl
            };

            // Step 3: Save Doctor profile.
            var doctor = await _doctorService.RegisterDoctorAsync(
                doctorDto);

            return CreatedAtAction(
                nameof(GetDoctorById),
                new { id = doctor.Id },
                doctor);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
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
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetDoctorByUserId(int userId)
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

    // Search doctors.
    [HttpGet("search")]
    public async Task<IActionResult> SearchDoctors([FromQuery] string? name,[FromQuery] string? specialization,[FromQuery] string? city)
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

    // Update Doctor profile.
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDoctor(Guid id,[FromBody] UpdateDoctorDto doctorDto)
    {
        var doctor = await _doctorService.UpdateDoctorAsync(id, doctorDto);

        if (doctor == null)
            return NotFound(new { message = "Doctor not found." });

        return Ok(doctor);
    }

    // Update Doctor approval status.
    [HttpPut("{id:guid}/approval-status")]
    public async Task<IActionResult> UpdateApprovalStatus(Guid id,[FromQuery] string status)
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
