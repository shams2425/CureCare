using System.ComponentModel.DataAnnotations;

namespace CureCare.Web.Models;

public class AppointmentViewModel
{
    public Guid Id { get; set; }
    public Guid? PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorSpecialization { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    public string VisitType { get; set; } = "In-Person";
    public string Status { get; set; } = "Pending";
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookAppointmentViewModel
{
    [Required(ErrorMessage = "Please select a doctor.")]
    [Display(Name = "Select Doctor")]
    public Guid? DoctorId { get; set; }

    public Guid? PatientId { get; set; }

    [Required(ErrorMessage = "Patient name is required.")]
    [Display(Name = "Patient Full Name")]
    public string PatientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Appointment date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Preferred Date")]
    public DateTime? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Please select a time slot.")]
    [Display(Name = "Time Slot")]
    public string TimeSlot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a consultation type.")]
    [Display(Name = "Visit Type")]
    public string VisitType { get; set; } = "In-Person";

    [Required(ErrorMessage = "Please describe the reason for your visit.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Please provide at least 5 characters.")]
    [Display(Name = "Reason / Symptoms")]
    public string Reason { get; set; } = string.Empty;

    public DoctorResponseViewModel? SelectedDoctor { get; set; }
    public List<DoctorResponseViewModel> AvailableDoctors { get; set; } = new();
    public bool IsAppointmentServicePending { get; set; }
    public string? ServiceMessage { get; set; }
}

public class AppointmentListViewModel
{
    public string PageTitle { get; set; } = string.Empty;
    public string PageSubtitle { get; set; } = string.Empty;
    public List<AppointmentViewModel> Appointments { get; set; } = new();
    public bool IsIntegrationPending { get; set; }
    public string? ServiceMessage { get; set; }
    public string? StatusFilter { get; set; }
}
