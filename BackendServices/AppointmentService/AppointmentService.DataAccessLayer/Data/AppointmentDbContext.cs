using AppointmentService.DataAccessLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppointmentService.DataAccessLayer.Data;

public class AppointmentDbContext : DbContext
{
    public AppointmentDbContext(DbContextOptions<AppointmentDbContext> options) : base(options)
    {

    }
    public DbSet<Appointment> Appointments { get; set; }
}
