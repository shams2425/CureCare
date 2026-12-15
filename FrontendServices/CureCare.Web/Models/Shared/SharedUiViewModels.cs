namespace CureCare.Web.Models;

public class ServiceBannerViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Variant { get; set; } = "warning"; // info, warning, danger
    public string IconClass { get; set; } = "bi-exclamation-triangle-fill";
}

public class DoctorCardViewModel
{
    public DoctorResponseViewModel Doctor { get; set; } = new();
    public string DetailsController { get; set; } = "Doctors";
    public string DetailsAction { get; set; } = "Details";
    public bool ShowBookButton { get; set; } = true;
}
