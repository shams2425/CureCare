using DoctorService.API.Services;
using DoctorService.BusinessLogicLayer;
using DoctorService.DataAccessLayer;

var builder = WebApplication.CreateBuilder(args);

// Register API controllers.
builder.Services.AddControllers();

// Register AuthService HTTP client.
builder.Services.AddHttpClient<AuthServiceClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ServiceUrls:AuthService"]!);
});

// Register BLL and AutoMapper dependencies.
builder.Services.AddBusinessLogicLayer();

// Register DAL dependencies.
builder.Services.AddDataAccessLayer();

// Register Swagger services.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Enable Swagger in development.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
