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

public record DashboardVM(VisitVM? Next, int Upcoming, int Completed, int Cancelled);
public record HistoryVM(List<VisitVM> Items, string Tab, int Page, int Pages,
    int Upcoming, int Past, int Cancelled);
public record RecordSummaryVM(int AppointmentId, DateTime Date, string Doctor, string Specialty);
public record RecordVM(int AppointmentId, DateTime CreatedAt, string DoctorName,
    string Symptoms, string Diagnosis, string Prescription, string? DoctorNotes);

public class BookingVM
{
    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Appointment date and time")]
    public DateTime? Date { get; set; }


    public PatientDetailsVM? Details { get; set; }


    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public DoctorVM? Doctor { get; set; }

    public DateTime? Day { get; set; }

    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public List<DateTime> Slots { get; set; } = [];
}

public class PatientDetailsVM
{
    [Required(ErrorMessage = "The {0} field is required."), MaxLength(50), Display(Name = "First Name")]
    public string FirstName { get; set; } = "";


    [Required(ErrorMessage = "The {0} field is required."), MaxLength(50), Display(Name = "Last Name")]
    public string LastName { get; set; } = "";


    [Required(ErrorMessage = "The {0} field is required."), MaxLength(20), Display(Name = "Mobile number"), RegularExpression(@"^(?:0|\+20)1[0125][0-9]{8}$",
        ErrorMessage = "Enter an Egyptian mobile number, e.g. 01012345678 or +201012345678.")]
    public string Phone { get; set; } = "";


    [Required(ErrorMessage = "The {0} field is required."), Range(0, 120), Display(Name = "Age")]
    public int? Age { get; set; }


    [Required(ErrorMessage = "The {0} field is required."), RegularExpression("^(Male|Female)$"), Display(Name = "Gender")]
    public string Gender { get; set; } = "";


    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "National ID"), RegularExpression(@"^[0-9]{14}$",
        ErrorMessage = "Enter the 14 digits of your national ID.")]
    public string NationalId { get; set; } = "";
}
