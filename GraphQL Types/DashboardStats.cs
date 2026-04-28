namespace HospitalManagement.GraphQL.Types
{
    public class DashboardStats
    {
        public int TotalPatients { get; set; }
        public int AppointmentsToday { get; set; }
        public double CancellationRate { get; set; }
    }
}
