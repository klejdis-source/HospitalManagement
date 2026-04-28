using HospitalManagement.Models;
using HotChocolate.Authorization;

namespace HospitalManagement.GraphQL.Subscriptions
{
    public class Subscription
    {
        [Authorize]
        [Subscribe]
        [Topic("AppointmentScheduled_{doctorId}")]
        public Appointment OnAppointmentScheduled(
            Guid doctorId,
            [EventMessage] Appointment appointment) => appointment;

        [Authorize]
        [Subscribe]
        [Topic("AppointmentCancelled_{doctorId}")]
        public Appointment OnAppointmentCancelled(
            Guid doctorId,
            [EventMessage] Appointment appointment) => appointment;


        [Authorize(Roles = new[] { "Admin" })]
        [Subscribe]
        [Topic("PatientAdmitted")]
        public Patient OnPatientAdmitted(
            [EventMessage] Patient patient) => patient;


        [Authorize]
        [Subscribe]
        [Topic("MedicalRecordCreated_{patientId}")]
        public MedicalRecord OnMedicalRecordCreated(
        Guid patientId,
         [EventMessage] MedicalRecord record) => record;  
    }
}
