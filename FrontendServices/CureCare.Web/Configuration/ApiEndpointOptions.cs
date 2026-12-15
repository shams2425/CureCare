namespace CureCare.Web.Configuration;

/// <summary>
/// Centralized API endpoint settings supporting direct microservice URLs
/// and seamless switching to an API Gateway once available.
/// </summary>
public class ApiEndpointOptions
{
    public const string SectionName = "ApiEndpoints";

    public bool UseApiGateway { get; set; }

    public string GatewayBaseUrl { get; set; } = string.Empty;

    public ServiceUrlsOptions Services { get; set; } = new();

    public GatewayPrefixesOptions GatewayPrefixes { get; set; } = new();

    public Uri? ResolveBaseAddress(string serviceKey, IConfiguration configuration)
    {
        if (UseApiGateway && !string.IsNullOrWhiteSpace(GatewayBaseUrl))
        {
            var gatewayUri = new Uri(EnsureTrailingSlash(GatewayBaseUrl));
            var prefix = serviceKey switch
            {
                "Auth" => GatewayPrefixes.Auth,
                "Patient" => GatewayPrefixes.Patient,
                "Doctor" => GatewayPrefixes.Doctor,
                "Appointment" => GatewayPrefixes.Appointment,
                _ => string.Empty
            };

            return string.IsNullOrWhiteSpace(prefix)
                ? gatewayUri
                : new Uri(gatewayUri, EnsureTrailingSlash(prefix));
        }

        var url = serviceKey switch
        {
            "Auth" => FirstNonEmpty(Services.AuthBaseUrl, configuration["AuthApi:BaseUrl"]),
            "Patient" => FirstNonEmpty(Services.PatientBaseUrl, configuration["PatientApi:BaseUrl"]),
            "Doctor" => FirstNonEmpty(Services.DoctorBaseUrl, configuration["DoctorApi:BaseUrl"]),
            "Appointment" => FirstNonEmpty(Services.AppointmentBaseUrl, configuration["AppointmentApi:BaseUrl"]),
            _ => null
        };

        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        return new Uri(EnsureTrailingSlash(url));
    }

    private static string? FirstNonEmpty(params string?[] candidates) =>
        candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));

    private static string EnsureTrailingSlash(string url) =>
        url.EndsWith('/') ? url : $"{url}/";
}

public class ServiceUrlsOptions
{
    public string AuthBaseUrl { get; set; } = string.Empty;
    public string PatientBaseUrl { get; set; } = string.Empty;
    public string DoctorBaseUrl { get; set; } = string.Empty;
    public string AppointmentBaseUrl { get; set; } = string.Empty;
}

public class GatewayPrefixesOptions
{
    public string Auth { get; set; } = "auth/";
    public string Patient { get; set; } = "patients/";
    public string Doctor { get; set; } = "doctors/";
    public string Appointment { get; set; } = "appointments/";
}
