using HospitalManagement.Data;
using HospitalManagement.GraphQL.Types;
using HospitalManagement.Models;
using HotChocolate.Authorization;
using HotChocolate.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace HospitalManagement.GraphQL.Mutations
{
    public class Mutation
    {
        // - Authentication -

        public async Task<string> Login(
            string username, string password,
            [Service] HospitalDbContext db,
            [Service] IConfiguration config)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                throw new GraphQLException("Invalid username or password.");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim("userId", user.Id.ToString()),
                new Claim("username", user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"],
                audience: config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(double.Parse(config["Jwt:ExpiryHours"]!)),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [Authorize]
        public async Task<bool> ChangePassword(
            string oldPassword, string newPassword,
            [Service] HospitalDbContext db,
            [Service] IHttpContextAccessor httpContext)
        {
            var userId = Guid.Parse(httpContext.HttpContext!.User.FindFirst("userId")!.Value);
            var user = await db.Users.FindAsync(userId);
            if (user == null || !BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash))
                throw new GraphQLException("Old password is incorrect.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await db.SaveChangesAsync();
            return true;
        }

        // - Patient -

        [Authorize(Roles = new[] { "Admin", "Receptionist" })]
        public async Task<Patient> RegisterPatient(
    string fullName, string gender, DateTime dateOfBirth,
    string phone, string email,
    [Service] HospitalDbContext db,
    [Service] ITopicEventSender sender)
        {
            var patient = new Patient
            {
                FullName = fullName,
                Gender = gender,
                DateOfBirth = dateOfBirth,
                Phone = phone,
                Email = email
            };
            db.Patients.Add(patient);
            await db.SaveChangesAsync();

            await sender.SendAsync("PatientAdmitted", patient);
            return patient;
        }

        [Authorize(Roles = new[] { "Admin", "Receptionist" })]
        public async Task<Patient?> UpdatePatient(
            Guid id, string? phone, string? email,
            [Service] HospitalDbContext db)
        {
            var patient = await db.Patients.FindAsync(id);
            if (patient == null || patient.IsDeleted)
                throw new GraphQLException("Patient not found.");

            if (phone != null) patient.Phone = phone;
            if (email != null) patient.Email = email;

            await db.SaveChangesAsync();
            return patient;
        }

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<bool> DischargePatient(Guid id, [Service] HospitalDbContext db)
        {
            var patient = await db.Patients.FindAsync(id);
            if (patient == null) throw new GraphQLException("Patient not found.");

            patient.IsDeleted = true;
            await db.SaveChangesAsync();
            return true;
        }

        // - Appointment -

        [Authorize(Roles = new[] { "Admin", "Receptionist" })]
        public async Task<ScheduleAppointmentPayload> ScheduleAppointment(
    Guid patientId, Guid doctorId, DateTime scheduledAt,
    [Service] HospitalDbContext db,
    [Service] ITopicEventSender sender)
        {
            if (scheduledAt < DateTime.UtcNow)
                return new ScheduleAppointmentPayload(
                    null, new ValidationError("Appointment date cannot be in the past.", "scheduledAt"));

            var windowStart = scheduledAt.AddMinutes(-30);
            var windowEnd = scheduledAt.AddMinutes(30);

            var conflicting = await db.Appointments.FirstOrDefaultAsync(a =>
                a.DoctorId == doctorId &&
                a.Status == AppointmentStatus.Scheduled &&
                a.ScheduledAt >= windowStart &&
                a.ScheduledAt <= windowEnd);
            if (conflicting != null )
                return new ScheduleAppointmentPayload(
                    null, null, new ConflictError(
                        "Doctor has a conflicting appointment in this time window.",
                        conflicting.Id,
                        conflicting.ScheduledAt));

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = doctorId,
                ScheduledAt = scheduledAt
            };
            db.Appointments.Add(appointment);
            await db.SaveChangesAsync();

            await sender.SendAsync($"AppointmentScheduled_{doctorId}", appointment);
            return new ScheduleAppointmentPayload(appointment, null, null);
        }

        [Authorize(Roles = new[] { "Admin", "Receptionist" })]
        public async Task<ScheduleAppointmentPayload> RescheduleAppointment(
            Guid id, DateTime newScheduledAt,
            [Service] HospitalDbContext db)
        {
            var appointment = await db.Appointments.FindAsync(id);
            if (appointment == null)
                return new ScheduleAppointmentPayload(
                    null, new ValidationError("Appointment not found.", "id"));

            if (newScheduledAt < DateTime.UtcNow)
                return new ScheduleAppointmentPayload(
                    null, new ValidationError("Appointment date cannot be in the past.", "newScheduledAt"));

            var windowStart = newScheduledAt.AddMinutes(-30);
            var windowEnd = newScheduledAt.AddMinutes(30);

            var conflicting = await db.Appointments.FirstOrDefaultAsync(a =>
                a.DoctorId == appointment.DoctorId &&
                a.Id != id &&
                a.Status == AppointmentStatus.Scheduled &&
                a.ScheduledAt >= windowStart &&
                a.ScheduledAt <= windowEnd);

            if (conflicting != null)
                return new ScheduleAppointmentPayload(
                    null, null, new ConflictError(
                        "Doctor has a conflicting appointment in this time window.",
                        conflicting.Id,
                        conflicting.ScheduledAt));

            appointment.ScheduledAt = newScheduledAt;
            await db.SaveChangesAsync();
            return new ScheduleAppointmentPayload(appointment, null, null);
        }

        [Authorize(Roles = new[] { "Admin", "Receptionist" })]
        public async Task<bool> CancelAppointment(
            Guid id,
            [Service] HospitalDbContext db,
            [Service] ITopicEventSender sender)
        {
            var appointment = await db.Appointments.FindAsync(id);
            if (appointment == null || appointment.Status != AppointmentStatus.Scheduled)
                return false;

            appointment.Status = AppointmentStatus.Cancelled;
            await db.SaveChangesAsync();

            await sender.SendAsync($"AppointmentCancelled_{appointment.DoctorId}", appointment);
            return true;
        }

        [Authorize(Roles = new[] { "Admin", "Doctor" })]
        public async Task<Appointment?> CompleteAppointment(
            Guid id, string? notes, [Service] HospitalDbContext db)
        {
            var appointment = await db.Appointments.FindAsync(id);
            if (appointment == null)
                throw new GraphQLException("Appointment not found.");

            appointment.Status = AppointmentStatus.Completed;
            appointment.Notes = notes;
            await db.SaveChangesAsync();
            return appointment;
        }

        // - Medical Record -

        [Authorize(Roles = new[] { "Doctor" })]
        public async Task<MedicalRecord> CreateMedicalRecord(
            Guid patientId, Guid doctorId,
            string diagnosis, string treatmentPlan,
            [Service] HospitalDbContext db,
            [Service] ITopicEventSender sender)
        {
            var record = new MedicalRecord
            {
                PatientId = patientId,
                DoctorId = doctorId,
                Diagnosis = diagnosis,
                TreatmentPlan = treatmentPlan
            };
            db.MedicalRecords.Add(record);
            await db.SaveChangesAsync();

            await sender.SendAsync($"MedicalRecordCreated_{patientId}", record);
            return record;
        }

        [Authorize(Roles = new[] { "Doctor" })]
        public async Task<MedicalRecord?> UpdateMedicalRecord(
            Guid id, string? diagnosis, string? treatmentPlan,
            [Service] HospitalDbContext db,
            [Service] IHttpContextAccessor httpContext)
        {
            var record = await db.MedicalRecords.FindAsync(id);
            if (record == null)
                throw new GraphQLException("Medical record not found.");

            var doctorId = Guid.Parse(httpContext.HttpContext!.User.FindFirst("userId")!.Value);
            if (record.DoctorId != doctorId)
                throw new GraphQLException("You can only update your own medical records.");

            if (diagnosis != null) record.Diagnosis = diagnosis;
            if (treatmentPlan != null) record.TreatmentPlan = treatmentPlan;

            await db.SaveChangesAsync();
            return record;
        }

        // - Admin — Doctor Management -

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<Doctor> AddDoctor(
            string fullName, Speciality specialty, string licenseNumber,
            [Service] HospitalDbContext db)
        {
            var doctor = new Doctor
            {
                FullName = fullName,
                Speciality = specialty,
                LicenseNumber = licenseNumber
            };
            db.Doctors.Add(doctor);
            await db.SaveChangesAsync();
            return doctor;
        }

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<Doctor?> UpdateDoctor(
            Guid id, string? fullName, Speciality? specialty, string? licenseNumber,
            [Service] HospitalDbContext db)
        {
            var doctor = await db.Doctors.FindAsync(id);
            if (doctor == null) throw new GraphQLException("Doctor not found.");

            if (fullName != null) doctor.FullName = fullName;
            if (specialty != null) doctor.Speciality = specialty.Value;
            if (licenseNumber != null) doctor.LicenseNumber = licenseNumber;

            await db.SaveChangesAsync();
            return doctor;
        }

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<bool> DeleteDoctor(Guid id, [Service] HospitalDbContext db)
        {
            var doctor = await db.Doctors.FindAsync(id);
            if (doctor == null) throw new GraphQLException("Doctor not found.");

            db.Doctors.Remove(doctor);
            await db.SaveChangesAsync();
            return true;
        }

        // - Admin — User Management -

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<User> AddUser(
            string username, string password, UserRole role, Guid? doctorId,
            [Service] HospitalDbContext db)
        {
            var user = new User
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role,
                DoctorId = doctorId
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user;
        }

        [Authorize(Roles = new[] { "Admin" })]
        public async Task<bool> DeleteUser(Guid id, [Service] HospitalDbContext db)
        {
            var user = await db.Users.FindAsync(id);
            if (user == null) throw new GraphQLException("User not found.");

            db.Users.Remove(user);
            await db.SaveChangesAsync();
            return true;
        }
    }
}