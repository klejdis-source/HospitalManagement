using HospitalManagement.Models;

namespace HospitalManagement.GraphQL.Types
{
    public class ConflictError
    {
        public string Message { get; set; }
        public Guid ConflictingAppointmentId { get; set; }
        public DateTime ConflictingScheduledAt { get; set; }

        public ConflictError(string message, Guid conflictingAppointmentId, DateTime conflictingScheduledAt)
        {
            Message = message;
            ConflictingAppointmentId = conflictingAppointmentId;
            ConflictingScheduledAt = conflictingScheduledAt;
        }
    }

    public class ValidationError
    {
        public string Message { get; set; }
        public string Field { get; set; }

        public ValidationError(string message, string field)
        {
            Message = message;
            Field = field;
        }
    }

    public class NotFoundError
    {
        public string Message { get; set; }

        public NotFoundError(string message)
        {
            Message = message;
        }
    }

    public class ScheduleAppointmentPayload
    {
        public Appointment? Appointment { get; set; }
        public ValidationError? ValidationError { get; set; }
        public ConflictError? ConflictError { get; set; }

        public ScheduleAppointmentPayload(
            Appointment? appointment,
            ValidationError? validationError,
            ConflictError? conflictError = null)
        {
            Appointment = appointment;
            ValidationError = validationError;
            ConflictError = conflictError;
        }
    }


    public class RegisterPatientPayload
    {
        public Patient? Patient { get; set; }
        public ValidationError? ValidationError { get; set; }

        public RegisterPatientPayload(Patient? patient, ValidationError? validationError)
        {
            Patient = patient;
            ValidationError = validationError;
        }
    }
}