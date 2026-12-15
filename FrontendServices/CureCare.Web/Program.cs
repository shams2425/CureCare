using CureCare.Web.Configuration;
using CureCare.Web.Services.Common;
using CureCare.Web.Services.Contracts;
using CureCare.Web.Services.Implementations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "CureCare.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(4);
});

// Bind centralized API endpoint settings (supports direct microservices or future API Gateway)
var apiOptions = builder.Configuration
    .GetSection(ApiEndpointOptions.SectionName)
    .Get<ApiEndpointOptions>() ?? new ApiEndpointOptions();
builder.Services.Configure<ApiEndpointOptions>(
    builder.Configuration.GetSection(ApiEndpointOptions.SectionName));

// Cookie authentication (ready for future JWT access_token storage in AuthenticationProperties)
builder.Services
    .AddAuthentication("CureCareCookie")
    .AddCookie("CureCareCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "CureCare.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// DelegatingHandler ready for future JWT Bearer propagation across microservices
builder.Services.AddTransient<AuthBearerDelegatingHandler>();

static void ConfigureTypedClient(
    HttpClient client,
    string serviceKey,
    ApiEndpointOptions options,
    IConfiguration configuration,
    bool required = true)
{
    var baseAddress = options.ResolveBaseAddress(serviceKey, configuration);
    if (baseAddress is not null)
    {
        client.BaseAddress = baseAddress;
    }
    else if (required)
    {
        throw new InvalidOperationException(
            $"API base URL for '{serviceKey}' is missing from appsettings.json.");
    }

    client.Timeout = TimeSpan.FromSeconds(25);
}

builder.Services
    .AddHttpClient<IAuthApiService, AuthApiService>(client =>
        ConfigureTypedClient(client, "Auth", apiOptions, builder.Configuration))
    .AddHttpMessageHandler<AuthBearerDelegatingHandler>();

builder.Services
    .AddHttpClient<IDoctorApiService, DoctorApiService>(client =>
        ConfigureTypedClient(client, "Doctor", apiOptions, builder.Configuration))
    .AddHttpMessageHandler<AuthBearerDelegatingHandler>();

builder.Services
    .AddHttpClient<IPatientApiService, PatientApiService>(client =>
        ConfigureTypedClient(client, "Patient", apiOptions, builder.Configuration))
    .AddHttpMessageHandler<AuthBearerDelegatingHandler>();

builder.Services
    .AddHttpClient<IAppointmentApiService, AppointmentApiService>(client =>
        ConfigureTypedClient(client, "Appointment", apiOptions, builder.Configuration, required: false))
    .AddHttpMessageHandler<AuthBearerDelegatingHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
