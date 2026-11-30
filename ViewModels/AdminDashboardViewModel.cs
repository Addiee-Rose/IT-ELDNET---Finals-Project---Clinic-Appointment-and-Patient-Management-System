namespace ClinicSystem.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TotalStaff { get; set; }

        public int PendingAppointments { get; set; }
        public int ApprovedAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }

        public List<DoctorAppointmentCount> AppointmentsPerDoctor { get; set; } = new List<DoctorAppointmentCount>();
    }

    public class DoctorAppointmentCount
    {
        public string DoctorName { get; set; } = string.Empty;
        public int Total { get; set; }
    }
}
