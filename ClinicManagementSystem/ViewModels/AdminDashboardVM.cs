namespace ClinicManagementSystem.ViewModels
{
    public class AdminDashboardVM
    {
        public int PatientsCount { get; set; }
        public int DoctorsCount { get; set; }
        public int MedicalRecordsCount { get; set; }
        public List<Appointment> TodayAppointments { get; set; } = [];

    }
}
