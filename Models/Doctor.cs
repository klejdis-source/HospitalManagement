using Microsoft.EntityFrameworkCore.Metadata;

namespace HospitalManagement.Models
{
    public class Doctor
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FullName { get; set; } = string.Empty;
        public Speciality Speciality { get; set; }
        public string LicenseNumber { get; set; } = string.Empty;
        public List<Appointment> Appointments { get; set; } = new();

    }

    public enum  Speciality
    {
       Cardiology,
       Neurology,
       GeneralPractice
    }
}
