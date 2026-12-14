using DoctorService.BusinessLogicLayer.Mappers;
using DoctorService.BusinessLogicLayer.ServiceContracts;
using DoctorService.BusinessLogicLayer.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DoctorService.BusinessLogicLayer;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLogicLayer(this IServiceCollection services)
    {
        services.AddAutoMapper(typeof(DoctorMappingProfile).Assembly);
        services.AddScoped<IDoctorService, DoctorServices>();
        return services;
    }
}
