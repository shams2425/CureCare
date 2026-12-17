namespace CureCare.Web.Models;

public class AdminDashboardViewModel
{
    public int TotalDoctors { get; set; }
    public int ApprovedDoctors { get; set; }
    public int PendingDoctors { get; set; }
    public int RejectedDoctors { get; set; }
    public int ActiveDoctors { get; set; }
    public int TotalPatients { get; set; }
    public int TotalAppointments { get; set; }
    public bool AppointmentsPendingIntegration { get; set; }
    public List<DoctorResponseViewModel> PendingDoctorList { get; set; } = new();
    public List<PatientResponseViewModel> RecentPatients { get; set; } = new();
    public string? DoctorServiceError { get; set; }
    public string? PatientServiceError { get; set; }
}

public class AdminManageDoctorsViewModel
{
    public string? SearchQuery { get; set; }
    public string? StatusFilter { get; set; }
    public List<DoctorResponseViewModel> Doctors { get; set; } = new();
    public int TotalCount { get; set; }
    public int ApprovedCount { get; set; }
    public int PendingCount { get; set; }
    public int RejectedCount { get; set; }
    public string? ServiceErrorMessage { get; set; }
}

public class AdminManagePatientsViewModel
{
    public string? SearchQuery { get; set; }
    public List<PatientResponseViewModel> Patients { get; set; } = new();
    public string? ServiceErrorMessage { get; set; }
}

public class AdminManageAppointmentsViewModel
{
    public string? StatusFilter { get; set; }
    public List<AppointmentViewModel> Appointments { get; set; } = new();
    public bool IsIntegrationPending { get; set; }
    public string? ServiceMessage { get; set; }
}

public class AdminDoctorDetailsViewModel
{
    public DoctorResponseViewModel? Doctor { get; set; }
    public string? ServiceErrorMessage { get; set; }
    public string? ReturnAction { get; set; }
    public string? StatusFilter { get; set; }
}
