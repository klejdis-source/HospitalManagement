using HospitalManagement.Data;
using HospitalManagement.GraphQL.Types;
using HospitalManagement.Models;
using HotChocolate.Authorization;
using HotChocolate.Data;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.GraphQL.Queries;

public class Query
{

    //  - Patients -
    [Authorize(Roles = new[] { "Admin", "Receptionist" })]
    public async Task<List<Patient>> GetPatients([Service] HospitalDbContext db) =>
        await db.Patients.Where(p => !p.IsDeleted).ToListAsync();




    [Authorize(Roles = new[] { "Admin", "Doctor", "Receptionist" })]
    public async Task<Patient?> GetPatient(Guid id, [Service] HospitalDbContext db) =>
        await db.Patients.Include(p => p.Appointments)
                         .Include(p => p.MedicalRecords)
                         .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);



    [Authorize(Roles = new[] { "Admin", "Receptionist" })]
    public async Task<List<Patient>> SearchPatients(string name, [Service] HospitalDbContext db) =>
        await db.Patients.Where(p => p.FullName.Contains(name) && !p.IsDeleted).ToListAsync();



    // - Doctors - 
    [Authorize]
    public async Task<List<Doctor>> GetDoctors([Service] HospitalDbContext db) =>
        await db.Doctors.ToListAsync();


    [Authorize(Roles = new[] { "Admin", "Doctor",})]
    public async Task<Doctor?> GetDoctor(Guid id, [Service] HospitalDbContext db) =>
        await db.Doctors.Include(d => d.Appointments)
                        .FirstOrDefaultAsync(d => d.Id == id);


    [Authorize]
    public async Task<List<Doctor>> GetDoctorsBySpeciality(Speciality speciality, [Service] HospitalDbContext db) =>
        await db.Doctors.Where(d => d.Speciality == speciality).ToListAsync();



    // - Apointments - 
    [Authorize(Roles = new[] { "Admin" })]
    [UsePaging(MaxPageSize = 50, DefaultPageSize = 10)]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Appointment> GetAppointments([Service] HospitalDbContext db) =>
    db.Appointments;


    [Authorize(Roles = new[] { "Admin", "Doctor", "Receptionist" })]
    public async Task<List<Appointment>> GetAppointmentsByPatient(Guid patientId, [Service] HospitalDbContext db) =>
        await db.Appointments.Where(a => a.PatientId == patientId).ToListAsync();


    [Authorize(Roles = new[] { "Admin", "Doctor" })]
    public async Task<List<Appointment>> GetAppointmentsByDoctor(Guid doctorId, [Service] HospitalDbContext db) =>
        await db.Appointments.Where(a => a.DoctorId == doctorId).ToListAsync();


    [Authorize(Roles = new[] { "Admin", "Receptionist" })]
    public async Task<List<Appointment>> GetAppointmentsByDate(DateTime date, [Service] HospitalDbContext db) =>
        await db.Appointments.Where(a => a.ScheduledAt.Date == date.Date).ToListAsync();


    [Authorize(Roles = new[] { "Admin", "Doctor", "Receptionist" })]
    public async Task<List<AppointmentDto>> GetAppointmentsWithDetails(
    [Service] HospitalDbContext db,
    DoctorDataLoader doctorLoader,
    PatientDataLoader patientLoader)
    {
        var appointments = await db.Appointments.ToListAsync();

        var doctorIds = appointments.Select(a => a.DoctorId).Distinct().ToArray();
        var patientIds = appointments.Select(a => a.PatientId).Distinct().ToArray();

        var doctors = await doctorLoader.LoadAsync(doctorIds);
        var patients = await patientLoader.LoadAsync(patientIds);

        return appointments.Select(a => new AppointmentDto
        {
            Id = a.Id,
            ScheduledAt = a.ScheduledAt,
            Status = a.Status,
            Notes = a.Notes,
            Doctor = doctors.FirstOrDefault(d => d?.Id == a.DoctorId),
            Patient = patients.FirstOrDefault(p => p?.Id == a.PatientId)
        }).ToList();
    }



    // - Medical Records - 
    [Authorize(Roles = new[] { "Admin", "Doctor" })]
    public async Task<List<MedicalRecord>> GetMedicalRecords(Guid patientId, [Service] HospitalDbContext db) =>
        await db.MedicalRecords.Where(r => r.PatientId == patientId).ToListAsync();


    [Authorize(Roles = new[] { "Admin", "Doctor" })]
    public async Task<MedicalRecord?> GetMedicalRecord(Guid id, [Service] HospitalDbContext db) =>
        await db.MedicalRecords.FirstOrDefaultAsync(r => r.Id == id);




    [Authorize(Roles = new[] { "Admin" })]
    public async Task<DashboardStats> GetDashboardStats([Service] HospitalDbContext db)
    {
        var totalPatients = await db.Patients.CountAsync(p => !p.IsDeleted);

        var today = DateTime.UtcNow.Date;
        var appointmentsToday = await db.Appointments
            .CountAsync(a => a.ScheduledAt.Date == today);

        var totalAppointments = await db.Appointments.CountAsync();
        var cancelledAppointments = await db.Appointments
            .CountAsync(a => a.Status == AppointmentStatus.Cancelled);

        var cancellationRate = totalAppointments == 0
            ? 0
            : Math.Round((double)cancelledAppointments / totalAppointments * 100, 2);

        return new DashboardStats
        {
            TotalPatients = totalPatients,
            AppointmentsToday = appointmentsToday,
            CancellationRate = cancellationRate
        };
    }


    [Authorize(Roles = new[] { "Admin" })]
    public async Task<List<AuditLog>> GetAuditLogs([Service] HospitalDbContext db) =>
    await db.AuditLogs.OrderByDescending(a => a.PerformedAt).ToListAsync();


}
