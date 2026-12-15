namespace CureCare.Web.Models;

public class PatientProfileViewModel
{
    public int AuthUserId { get; set; }
    public string AccountFullName { get; set; } = string.Empty;
    public string AccountEmail { get; set; } = string.Empty;

    public PatientResponseViewModel? LinkedPatient { get; set; }
    public CreatePatientViewModel NewProfile { get; set; } = new();
    public UpdatePatientViewModel EditProfile { get; set; } = new();

    public Guid? SearchPatientId { get; set; }
    public string? ServiceErrorMessage { get; set; }
    public bool HasLinkedProfile => LinkedPatient is not null;
}

public class PatientSearchDoctorsViewModel
{
    public string? Name { get; set; }
    public string? Specialization { get; set; }
    public string? City { get; set; }
    public List<DoctorResponseViewModel> Doctors { get; set; } = new();
    public List<string> AvailableSpecializations { get; set; } = new();
    public List<string> AvailableCities { get; set; } = new();
    public string? ServiceErrorMessage { get; set; }
}
