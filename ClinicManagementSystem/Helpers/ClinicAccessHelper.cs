namespace ClinicManagementSystem.Helpers
{
    public class ClinicAccessHelper
    {
        private readonly IRepository<Doctor> _doctorRepository;

        public ClinicAccessHelper(IRepository<Doctor> doctorRepository)
        {
            _doctorRepository = doctorRepository;
        }

        public static string? GetUserId(ClaimsPrincipal user)
            => user.FindFirstValue(ClaimTypes.NameIdentifier);

        public static bool IsAdmin(ClaimsPrincipal user)
            => user.IsInRole(RoleConstants.ADMIN_ROLE);

        public async Task<int?> GetCurrentDoctorIdAsync(ClaimsPrincipal user, CancellationToken ct = default)
        {
            var userId = GetUserId(user);
            if (string.IsNullOrEmpty(userId))
                return null;

            var doctor = await _doctorRepository
                .Get(d => d.UserId == userId, tracked: false)
                .FirstOrDefaultAsync(ct);

            return doctor?.Id;
        }

        public async Task<bool> CanAccessAppointmentAsync(
            ClaimsPrincipal user,
            Appointment appointment,
            CancellationToken ct = default)
        {
            if (IsAdmin(user))
                return true;

            if (user.IsInRole(RoleConstants.DOCTOR_ROLE))
            {
                var doctorId = await GetCurrentDoctorIdAsync(user, ct);
                return doctorId.HasValue && appointment.DoctorId == doctorId.Value;
            }

            return false;
        }
    }
}
