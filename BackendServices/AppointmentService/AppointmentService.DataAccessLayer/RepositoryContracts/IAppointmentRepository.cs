
using AppointmentService.DataAccessLayer.Entities;

namespace AppointmentService.DataAccessLayer.RepositoryContracts;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(Guid id);

    Task<IEnumerable<Appointment>> GetAllAsync();

    Task<IEnumerable<Appointment>> GetByPatientIdAsync(Guid patientId);

    Task<IEnumerable<Appointment>> GetByDoctorIdAsync(Guid doctorId);

    Task<bool> HasOverlappingAppointmentAsync(Guid doctorId,DateTime appointmentDate,TimeSpan startTime,TimeSpan endTime);

    Task AddAsync(Appointment appointment);

    Task<bool> UpdateStatusAsync(Guid id, string status);
}
