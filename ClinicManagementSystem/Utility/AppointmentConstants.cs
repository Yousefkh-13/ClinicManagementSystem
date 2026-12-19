namespace ClinicManagementSystem.Utility
{
    public class AppointmentConstants
    {
        public const string Scheduled = "Scheduled";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public const string NoShow = "NoShow";

        public static readonly IReadOnlySet<string> AllowedStatuses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
            Scheduled,
            Completed,
            Cancelled,
            NoShow
            };
    }
}
