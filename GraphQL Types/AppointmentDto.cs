using HospitalManagement.Models;

namespace HospitalManagement.GraphQL.Types
{
    public class AppointmentDto
    {
        public Guid Id { get; set; }
        public DateTime ScheduledAt { get; set; }
        public AppointmentStatus Status { get; set; }
        public string? Notes { get; set; }
        public Doctor? Doctor { get; set; }
        public Patient? Patient { get; set; }
    }
}
