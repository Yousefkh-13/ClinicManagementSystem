using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

[Area(AreaConstants.PATIENT_CONSTANT)]
[Authorize(Roles = RoleConstants.PATIENT_ROLE)]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class PortalController : Controller
{
    protected static IQueryable<DoctorVM> Cards(IQueryable<Doctor> doctors) =>
        doctors.Where(d => !d.IsDeleted && d.Specialty.IsActive)
            .OrderBy(d => d.User.FirstName).ThenBy(d => d.User.LastName)
            .Select(d => new DoctorVM(d.Id, d.User.FirstName + " " + d.User.LastName,
                IsArabic && d.Specialty.NameAr != null ? d.Specialty.NameAr : d.Specialty.Name, d.Specialty.CheckupPrice, d.WorkingHours));

    protected static IQueryable<VisitVM> Visits(IQueryable<Appointment> appointments) =>
        appointments.Select(a => new VisitVM(a.Id, a.AppointmentDate, a.AppointmentStatus,
            a.Doctor.User.FirstName + " " + a.Doctor.User.LastName, 
            IsArabic && a.Doctor.Specialty.NameAr != null ? a.Doctor.Specialty.NameAr : a.Doctor.Specialty.Name,
            a.CreatedByUser.FirstName + " " + a.CreatedByUser.LastName, a.MedicalRecord != null));

    protected static bool IsArabic =>
    System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
}
