using Microsoft.AspNetCore.Identity;

namespace HospitalManagement.Models
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public Guid? DoctorId { get; set; }
        public Doctor? Doctor { get; set; }

    }

    public enum  UserRole
    {
        Admin,
        Doctor,
        Receptionist
    }
}
