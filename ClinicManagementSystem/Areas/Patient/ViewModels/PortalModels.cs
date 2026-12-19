namespace ClinicManagementSystem.Areas.PatientPortal.ViewModels;

public record SpecialtyVM(int Id, string Name, decimal Price);
public record DoctorVM(int Id, string Name, string Specialty, decimal Price, string? Hours);
public record DirectoryVM(List<SpecialtyVM> Specialties, List<DoctorVM> Doctors, int? SpecialtyId, string? Search);
public record VisitVM(int Id, DateTime Date, string Status, string DoctorName, string Specialty,
    string CreatedBy, bool HasRecord)
{
    public bool CanCancel(DateTime now) =>
        Status == AppointmentConstants.Scheduled && Date > now && !HasRecord;
}

public record DashboardVM(VisitVM? Next, int Upcoming, int Past);
public record HistoryVM(List<VisitVM> Upcoming, List<VisitVM> Past);
public record RecordVM(int AppointmentId, DateTime CreatedAt, string DoctorName,
    string Symptoms, string Diagnosis, string Prescription, string? DoctorNotes);

public class BookingVM
{
    [Required, Display(Name = "Appointment date and time")]
    public DateTime? Date { get; set; }

    public PatientDetailsVM? Details { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public DoctorVM? Doctor { get; set; }
}

public class PatientDetailsVM
{
    [Required, MaxLength(50), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(50), Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [Required, Phone, MaxLength(20)]
    public string Phone { get; set; } = "";

    [Required, Range(0, 120)]
    public int? Age { get; set; }

    [Required, RegularExpression("^(Male|Female)$")]
    public string Gender { get; set; } = "";

    [Required, MaxLength(20), Display(Name = "National ID")]
    public string NationalId { get; set; } = "";
}
