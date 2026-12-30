using System.Data;
using ClinicManagementSystem.Areas.PatientPortal.ViewModels;
using ClinicManagementSystem.Data;
using Microsoft.Data.SqlClient;
using ClinicManagementSystem.Resources;
using Microsoft.Extensions.Localization;

namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

public class AppointmentsController(ApplicationDbContext db, 
    IRepository<Appointment> appointments,
    IRepository<Doctor> doctors, 
    UserManager<ApplicationUser> users, 
    IRepository<Models.Patient> patients,
    ILogger<AppointmentsController> logger, 
    IStringLocalizer<SharedResource> localizer) : PatientAccountController(users, patients)


{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct, string tab = "upcoming", int page = 1)
    {
        const int pageSize = 6;
        if (tab is not ("past" or "cancelled")) tab = "upcoming";
        var (account, patientId) = await ProfileAsync(ct);
        if (account == null) return Forbid();
        if (patientId == null) return View(new HistoryVM([], tab, 1, 1, 0, 0, 0));

        var now = DateTime.Now;
        var mine = appointments.Get(a => a.PatientId == patientId, tracked: false, ignoreFilters: true);
        var upcoming = mine.Where(a => a.AppointmentStatus == AppointmentConstants.Scheduled &&
            a.AppointmentDate > now);
        var cancelled = mine.Where(a => a.AppointmentStatus == AppointmentConstants.Cancelled);
        var past = mine.Where(a => a.AppointmentStatus != AppointmentConstants.Cancelled &&
            (a.AppointmentDate <= now || a.AppointmentStatus != AppointmentConstants.Scheduled));

        var upcomingCount = await upcoming.CountAsync(ct);
        var pastCount = await past.CountAsync(ct);
        var cancelledCount = await cancelled.CountAsync(ct);
        var (query, total) = tab switch
        {
            "cancelled" => (cancelled, cancelledCount),
            "past" => (past, pastCount),
            _ => (upcoming, upcomingCount)
        };
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var ordered = tab == "upcoming" ? query.OrderBy(a => a.AppointmentDate)
            : query.OrderByDescending(a => a.AppointmentDate);
        var items = await Visits(ordered.ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync(ct);
        return View(new HistoryVM(items, tab, page, pages, upcomingCount, pastCount, cancelledCount));
    }

    private Task<DoctorVM?> DoctorAsync(int id, CancellationToken ct) =>
        Cards(doctors.Get(d => d.Id == id, tracked: false)).SingleOrDefaultAsync(ct);

    private static DateTime BookingDay(DateTime? day) =>
    day is { } d && d.Date >= DateTime.Today && d.Date <= DateTime.Today.AddMonths(3) ? d.Date : DateTime.Today;

    private async Task<List<DateTime>> FreeSlotsAsync(int doctorId, string? hours, DateTime day, CancellationToken ct)
    {
        if (WorkingSchedule.Parse(hours) is not { } schedule || !schedule.Days.Contains((int)day.DayOfWeek))
            return [];

        var nextDay = day.AddDays(1);
        var taken = await appointments.Get(a => a.DoctorId == doctorId && a.AppointmentDate >= day &&
                a.AppointmentDate < nextDay && a.AppointmentStatus != AppointmentConstants.Cancelled, tracked: false)
            .Select(a => a.AppointmentDate).ToListAsync(ct);

        var slots = new List<DateTime>();
        for (int m = schedule.StartMinute; m < schedule.EndMinute; m += ClinicShifts.SlotMinutes)
        {
            var slot = day.AddMinutes(m);
            if (slot > DateTime.Now && !taken.Any(t => t >= slot && t < slot.AddMinutes(ClinicShifts.SlotMinutes)))
                slots.Add(slot);
        }
        return slots;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int id, DateTime? day, CancellationToken ct)
    {
        var doctor = await DoctorAsync(id, ct);
        if (doctor == null) return NotFound();

        var model = new BookingVM { Doctor = doctor };

        model.Day = BookingDay(day);
        model.Slots = await FreeSlotsAsync(id, doctor.Hours, model.Day.Value, ct);

        var (user, patientId) = await ProfileAsync(ct);
        if (user == null) return Forbid();
        if (patientId == null)
        {
            model.Details = new PatientDetailsVM
            {
                FirstName = user.FirstName, LastName = user.LastName, Phone = user.PhoneNumber ?? ""
            };
        }
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(int id, BookingVM model, CancellationToken ct)
    {
        try
        {
            // Keep the profile lookup, slot check and both inserts in one transaction.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            model.Doctor = await DoctorAsync(id, ct);
            if (model.Doctor == null) return NotFound();

            model.Day = BookingDay(model.Date ?? model.Day);
            model.Slots = await FreeSlotsAsync(id, model.Doctor.Hours, model.Day.Value, ct);

            var (user, patientId) = await ProfileAsync(ct);
            if (user == null) return Forbid();
            if (patientId == null && model.Details == null)
                return RedirectToAction(nameof(Create), new { id });
            if (patientId != null) model.Details = null;

            if (model.Date is not DateTime date || date <= DateTime.Now ||
                date >= DateTime.MaxValue.AddMinutes(-1) || date.Ticks % TimeSpan.TicksPerMinute != 0)
                ModelState.AddModelError(nameof(model.Date), localizer["Choose a future time in whole minutes."]);
            else if (WorkingSchedule.Parse(model.Doctor.Hours) is not { } schedule)
                ModelState.AddModelError(nameof(model.Date), localizer["Online booking is unavailable. Contact reception to confirm working hours."]);
            else if (!schedule.Allows(date) ||
                     (date.Hour * 60 + date.Minute - schedule.StartMinute) % ClinicShifts.SlotMinutes != 0)
                ModelState.AddModelError(nameof(model.Date), localizer["Choose a time within {0}, before closing.", model.Doctor.Hours ?? ""]);
            if (!ModelState.IsValid) return View(model);

            var start = model.Date!.Value;
            var end = start.AddMinutes(ClinicShifts.SlotMinutes);
            if (await appointments.Get(a => (a.DoctorId == id || (patientId != null && a.PatientId == patientId)) &&
                    a.AppointmentDate >= start && a.AppointmentDate < end &&
                    a.AppointmentStatus != AppointmentConstants.Cancelled, tracked: false).AnyAsync(ct))
            {
                ModelState.AddModelError(nameof(model.Date), localizer["This time is unavailable for you or the doctor. Choose another time."]);
                return View(model);
            }

            if (patientId.HasValue)
            {
                var bookingDay = start.Date;
                var hasVisit = await appointments.Get(a => a.PatientId == patientId && a.DoctorId == id &&
                        a.AppointmentDate.Date == bookingDay && a.AppointmentStatus != AppointmentConstants.Cancelled,
                        tracked: false).AnyAsync(ct);
                if (hasVisit)
                {
                    ModelState.AddModelError(nameof(model.Date),
                        localizer["You already have an appointment with this doctor on that day. Choose another day or cancel your existing booking first."]);
                    return View(model);
                }
            }

            if (patientId == null)
            {
                var details = model.Details!;
                var nationalId = details.NationalId.Trim();
                if (await Patients.Get(p => p.NationalId == nationalId, tracked: false).AnyAsync(ct))
                {
                    return BookingFailed(model);
                }

                var patient = new Models.Patient
                {
                    FName = details.FirstName.Trim(), LName = details.LastName.Trim(),
                    Phone = details.Phone.Trim(), Age = details.Age!.Value,
                    Gender = details.Gender, NationalId = nationalId
                };
                if (!await Patients.CreateAsync(patient, ct) || await Patients.CommitAsync(ct) <= 0)
                    return BookingFailed(model);

                patientId = patient.Id;
                var link = await Users.AddClaimAsync(user, new Claim(ProfileClaim, patient.Id.ToString()));
                if (!link.Succeeded)
                    return BookingFailed(model);
            }

            var appointment = new Appointment
            {
                PatientId = patientId.Value, DoctorId = id, AppointmentDate = start,
                AppointmentStatus = AppointmentConstants.Scheduled, CreatedByUserId = user.Id
            };
            if (!await appointments.CreateAsync(appointment, ct) || await appointments.CommitAsync(ct) <= 0)
                return BookingFailed(model);

            await transaction.CommitAsync(ct);
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 or 2601 or 2627 })
        {
            TempData["Error"] = localizer["The booking changed while you were submitting. Check your appointments and retry."].Value;
            return RedirectToAction(nameof(Index));
        }

        catch (Exception ex) when (ex is SqlException or DbUpdateException)
        {
            logger.LogError("Booking could not be confirmed for doctor {DoctorId} ({ErrorType})", id, ex.GetType().Name);
            TempData["Error"] = localizer["We couldn't confirm the booking. Check your appointments before trying again."].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData["Notice"] = localizer["Your appointment is confirmed."].Value;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult BookingFailed(BookingVM model)
    {
        // Returning before CommitAsync disposes the uncommitted SQL transaction.
        ModelState.AddModelError(string.Empty, localizer["We couldn't complete your booking. Check your details or contact reception."]);
        return View("Create", model);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        try
        {
            return await CancelOwnedAppointmentAsync(id, ct);
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException)
        {
            logger.LogError("Cancellation could not be confirmed for appointment {Id} ({ErrorType})", id, ex.GetType().Name);
            TempData["Error"] = localizer["We couldn't confirm cancellation. Check the appointment status before retrying."].Value;
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task<IActionResult> CancelOwnedAppointmentAsync(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var (user, patientId) = await ProfileAsync(ct);
        if (user == null || patientId is not > 0) return NotFound();

        var now = DateTime.Now;
        var appointment = await appointments.Get(a => a.Id == id && a.PatientId == patientId &&
                a.AppointmentStatus == AppointmentConstants.Scheduled &&
                a.AppointmentDate > now && a.MedicalRecord == null, tracked: true)
            .SingleOrDefaultAsync(ct);
        if (appointment == null) return NotFound();

        appointment.AppointmentStatus = AppointmentConstants.Cancelled;
        
        appointment.UpdatedByUserId = user.Id;

        if (!appointments.Update(appointment) || await appointments.CommitAsync(ct) <= 0)
        {
            TempData["Error"] = localizer["We couldn't cancel your appointment. Please try again."].Value;
            return RedirectToAction(nameof(Index));
        }
        await transaction.CommitAsync(ct);
        logger.LogInformation("Appointment {AppointmentId} cancelled by patient account {UserId}", id, user.Id);
        TempData["Notice"] = localizer["Appointment cancelled."].Value;
        return RedirectToAction(nameof(Index), new { tab = "cancelled" });
    }
}
