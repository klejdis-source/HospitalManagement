using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

namespace HospitalManagement.Models
{
    public class Appointment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PatientId { get; set; }
        public Patient Patient { get; set; } = null!;
        public Guid DoctorId { get; set; }
        public Doctor Doctor { get; set; } = null!;
        public DateTime ScheduledAt { get; set; }
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
        public string? Notes { get; set; }

    }

    public enum AppointmentStatus
    {
        Scheduled,
        Completed,
        Cancelled
    }
}
