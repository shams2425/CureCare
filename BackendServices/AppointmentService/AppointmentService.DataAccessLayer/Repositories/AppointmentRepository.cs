using AppointmentService.DataAccessLayer.Data;
using AppointmentService.DataAccessLayer.Entities;
using AppointmentService.DataAccessLayer.RepositoryContracts;
using Microsoft.EntityFrameworkCore;

namespace AppointmentService.DataAccessLayer.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly AppointmentDbContext _db;

    public AppointmentRepository(AppointmentDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Appointment appointment)
    {
        await _db.Appointments.AddAsync(appointment);
        await _db.SaveChangesAsync();
    }

    public async Task<IEnumerable<Appointment>> GetAllAsync()
    {
       return await _db.Appointments.ToListAsync();
    }

    public async Task<IEnumerable<Appointment>> GetByDoctorIdAsync(Guid doctorId)
    {
        return await _db.Appointments.Where(a => a.DoctorId == doctorId).ToListAsync();
    }

    public async Task<Appointment?> GetByIdAsync(Guid id)
    {
      return await  _db.Appointments.FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IEnumerable<Appointment>> GetByPatientIdAsync(Guid patientId)
    {
        return await _db.Appointments.Where(a => a.PatientId == patientId).ToListAsync();
    }

    public async Task<bool> HasOverlappingAppointmentAsync(Guid doctorId, DateTime appointmentDate, TimeSpan startTime, TimeSpan endTime)
    {
        return await _db.Appointments.AnyAsync(a => a.DoctorId == doctorId && a.AppointmentDate == appointmentDate &&
                a.Status != "Cancelled" && a.Status != "Rejected" && startTime <a.EndTime && endTime > a.StartTime);
    }

    public async Task<bool> UpdateStatusAsync(Guid id, string status)
    {
        Appointment appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment == null)
        {
            return false;
        }
        appointment.Status = status;
        appointment.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }
}
