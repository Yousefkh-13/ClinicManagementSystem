using ClinicManagementSystem.Data;
using ClinicManagementSystem.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
public class PatientsController : Controller
{
    private readonly IRepository<Patient> _patientRepository;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;

    public PatientsController(IRepository<Patient> patientRepository,
        IStringLocalizer<SharedResource> localizer,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        _patientRepository = patientRepository;
        _localizer = localizer;
        _userManager = userManager;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchString, string? sortOrder, int page = 1, CancellationToken ct = default)
    {
        int pageSize = 10;

        var patients = _patientRepository.Get(tracked: false);

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            patients = patients.Where(p =>
                p.NationalId == searchString ||
                p.Phone.Contains(searchString));
        }

        var links = _context.UserClaims.Where(c => c.ClaimType == PatientClaimConstants.PATIENT_ID);
        var lockedUsers = _context.UserClaims
            .Where(c => c.ClaimType == PatientClaimConstants.RECORDS_LOCKED)
            .Select(c => c.UserId);

        patients = sortOrder switch
        {
            "name_desc" => patients.OrderByDescending(p => p.FName).ThenByDescending(p => p.LName),
            "age" => patients.OrderBy(p => p.Age),
            "age_desc" => patients.OrderByDescending(p => p.Age),
            "newest" => patients.OrderByDescending(p => p.Id),
            "latest_accounts" => patients
                .Where(p => links.Any(c => c.ClaimValue == p.Id.ToString()))
                .OrderByDescending(p => links.Where(c => c.ClaimValue == p.Id.ToString()).Max(c => c.Id)),
            "awaiting" => patients
                .Where(p => links.Any(c => c.ClaimValue == p.Id.ToString() && lockedUsers.Contains(c.UserId)))
                .OrderBy(p => p.FName),
            "no_account" => patients
                .Where(p => !links.Any(c => c.ClaimValue == p.Id.ToString()))
                .OrderBy(p => p.FName),
            _ => patients.OrderBy(p => p.FName).ThenBy(p => p.LName)
        };

        int totalPatients = await patients.CountAsync(ct);
        int totalPages = (int)Math.Ceiling(totalPatients / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        page = Math.Max(1, page);

        var result = await patients
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        ViewBag.SortOrder = sortOrder;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.SearchString = searchString;

        var accounts = new Dictionary<int, (string? Email, bool Locked)>();
        foreach (var patient in result)
        {
            var account = await GetLinkedAccountAsync(patient.Id);
            if (account is null) continue;

            var locked = (await _userManager.GetClaimsAsync(account))
                .Any(c => c.Type == PatientClaimConstants.RECORDS_LOCKED);
            accounts[patient.Id] = (account.Email, locked);
        }
        ViewBag.Accounts = accounts;

        return View(result);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreatePatientVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePatientVM createPatientVM, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(createPatientVM.NationalId))
        {
            bool nationalIdExists = await _patientRepository
                .Get(p => p.NationalId == createPatientVM.NationalId, tracked: false)
                .AnyAsync(ct);

            if (nationalIdExists)
            {
                ModelState.AddModelError(nameof(createPatientVM.NationalId), _localizer["This National ID is already registered."]);
            }
        }

        if (!ModelState.IsValid)
            return View(createPatientVM);

        var patient = new Patient
        {
            FName = createPatientVM.FName,
            LName = createPatientVM.LName,
            NationalId = createPatientVM.NationalId,
            Phone = createPatientVM.Phone,
            Age = createPatientVM.Age,
            Gender = createPatientVM.Gender
        };

        var created = await _patientRepository.CreateAsync(patient, ct);
        if (!created)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not create the patient."].Value;
            ModelState.AddModelError(string.Empty, _localizer["Could not create the patient."]);
            return View(createPatientVM);
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save the patient to the database."].Value;
            ModelState.AddModelError(string.Empty, _localizer["Could not save the patient to the database."]);
            return View(createPatientVM);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Patient created successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Update(int id)
    {
        var patient = _patientRepository.GetOne(p => p.Id == id, tracked: false);
        if (patient is null)
            return NotFound();

        var updatePatientVM = new UpdatePatientVM
        {
            Id = patient.Id,
            FName = patient.FName,
            LName = patient.LName,
            NationalId = patient.NationalId,
            Phone = patient.Phone,
            Age = patient.Age,
            Gender = patient.Gender
        };

        var account = await GetLinkedAccountAsync(id);
        ViewBag.AccountEmail = account?.Email;
        ViewBag.RecordsLocked = account is not null &&
            (await _userManager.GetClaimsAsync(account)).Any(c => c.Type == PatientClaimConstants.RECORDS_LOCKED);
        
        return View(updatePatientVM);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, UpdatePatientVM updatePatientVM, CancellationToken ct = default)
    {
        if (id != updatePatientVM.Id)
            return BadRequest();

        if (!string.IsNullOrWhiteSpace(updatePatientVM.NationalId))
        {
            bool nationalIdExists = await _patientRepository
                .Get(p => p.NationalId == updatePatientVM.NationalId && p.Id != updatePatientVM.Id, tracked: false)
                .AnyAsync(ct);

            if (nationalIdExists)
            {
                ModelState.AddModelError(nameof(updatePatientVM.NationalId), _localizer["This National ID is already registered."]);
            }
        }

        if (!ModelState.IsValid)
            return View(updatePatientVM);

        var existingPatient = _patientRepository.GetOne(p => p.Id == id, tracked: true);
        if (existingPatient is null)
            return NotFound();

        existingPatient.FName = updatePatientVM.FName;
        existingPatient.LName = updatePatientVM.LName;
        existingPatient.NationalId = updatePatientVM.NationalId;
        existingPatient.Phone = updatePatientVM.Phone;
        existingPatient.Age = updatePatientVM.Age;
        existingPatient.Gender = updatePatientVM.Gender;

        var updated = _patientRepository.Update(existingPatient);
        if (!updated)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not update the patient."].Value;
            ModelState.AddModelError(string.Empty, _localizer["Could not update the patient."]);
            return View(updatePatientVM);
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not save patient changes to the database."].Value;
            ModelState.AddModelError(string.Empty, _localizer["Could not save patient changes to the database."]);
            return View(updatePatientVM);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Patient updated successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        var patient = _patientRepository.GetOne(p => p.Id == id, tracked: true);
        if (patient is null)
            return NotFound();

        var deleted = _patientRepository.Delete(patient);
        if (!deleted)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Could not delete the patient."].Value;
            return RedirectToAction(nameof(Index));
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["Unable to delete this patient because they have related records."].Value;
            return RedirectToAction(nameof(Index));
        }

        var account = await GetLinkedAccountAsync(id);
        if (account is not null)
        {
            var claims = (await _userManager.GetClaimsAsync(account))
                .Where(c => c.Type == PatientClaimConstants.PATIENT_ID || c.Type == PatientClaimConstants.RECORDS_LOCKED)
                .ToList();
            await _userManager.RemoveClaimsAsync(account, claims);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Patient deleted successfully"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAccount(int id)
    {
        var account = await GetLinkedAccountAsync(id);
        if (account is null)
            return NotFound();

        var locks = (await _userManager.GetClaimsAsync(account))
            .Where(c => c.Type == PatientClaimConstants.RECORDS_LOCKED)
            .ToList();
        await _userManager.RemoveClaimsAsync(account, locks);

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Account confirmed."].Value;
        return RedirectToAction(nameof(Update), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlinkAccount(int id)
    {
        var account = await GetLinkedAccountAsync(id);
        if (account is null)
            return NotFound();

        var claims = (await _userManager.GetClaimsAsync(account))
            .Where(c => c.Type == PatientClaimConstants.PATIENT_ID || c.Type == PatientClaimConstants.RECORDS_LOCKED)
            .ToList();
        await _userManager.RemoveClaimsAsync(account, claims);

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Account unlinked."].Value;
        return RedirectToAction(nameof(Update), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkAccount(int id, string? email)
    {
        if (_patientRepository.GetOne(p => p.Id == id) is null || await GetLinkedAccountAsync(id) is not null)
            return NotFound();

        var account = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email.Trim());
        if (account is null || !account.EmailConfirmed ||
            !await _userManager.IsInRoleAsync(account, RoleConstants.PATIENT_ROLE))
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["No confirmed patient account found with this email."].Value;
            return RedirectToAction(nameof(Update), new { id });
        }

        var claims = await _userManager.GetClaimsAsync(account);
        if (claims.Any(c => c.Type == PatientClaimConstants.PATIENT_ID))
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = _localizer["This account is already linked to another patient."].Value;
            return RedirectToAction(nameof(Update), new { id });
        }

        var old = claims
            .Where(c => c.Type == PatientClaimConstants.PENDING_PATIENT_ID || c.Type == PatientClaimConstants.RECORDS_LOCKED)
            .ToList();
        await _userManager.RemoveClaimsAsync(account, old);
        await _userManager.AddClaimAsync(account, new Claim(PatientClaimConstants.PATIENT_ID, id.ToString()));

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = _localizer["Account linked."].Value;
        return RedirectToAction(nameof(Update), new { id });
    }

    private async Task<ApplicationUser?> GetLinkedAccountAsync(int patientId)
    {
        var owners = await _userManager.GetUsersForClaimAsync(
            new Claim(PatientClaimConstants.PATIENT_ID, patientId.ToString()));
        return owners.FirstOrDefault();
    }

}
