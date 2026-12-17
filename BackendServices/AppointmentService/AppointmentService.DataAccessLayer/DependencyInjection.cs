using AppointmentService.DataAccessLayer.Data;
using AppointmentService.DataAccessLayer.Repositories;
using AppointmentService.DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppointmentService.DataAccessLayer.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccessLayer(this IServiceCollection services,IConfiguration configuration)
    {
        services.AddDbContext<AppointmentDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("AppointmentDb")));

        services.AddScoped<IAppointmentRepository, AppointmentRepository>();

        return services;
    }
}
