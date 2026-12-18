using Microsoft.AspNetCore.Authorization;
#region Oldcode without repository pattern and Dependency Injection
//namespace ClinicManagementSystem.Areas.Admin.Controllers
//{
//    [Area(AreaConstants.ADMIN_CONSTANT)]
//    [Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
//    public class PatientsController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public PatientsController(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        public async Task<IActionResult> Index(string? searchString, int page = 1)
//        {
//            int pageSize = 10;

//            var patients = _context.Patients.AsQueryable();

//            if (!string.IsNullOrWhiteSpace(searchString))
//            {
//                patients = patients.Where(p =>
//                    p.NationalId == searchString ||
//                    p.Phone.Contains(searchString));
//            }

//            int totalPatients = await patients.CountAsync();

//            int totalPages = (int)Math.Ceiling(totalPatients / (double)pageSize);

//            if (totalPages > 0 && page > totalPages)
//            {
//                page = totalPages;
//            }

//            page = Math.Max(1, page);

//            var result = await patients
//                .AsNoTracking()
//                .OrderBy(p => p.FName)
//                .ThenBy(p => p.LName)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            ViewBag.CurrentPage = page;
//            ViewBag.TotalPages = totalPages;
//            ViewBag.SearchString = searchString;

//            return View(result);
//        }


//        [HttpGet]
//        public IActionResult Create()
//        {
//            return View();
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(Patient patient)
//        {
//            if (!string.IsNullOrWhiteSpace(patient.NationalId))
//            {
//                bool nationalIdExists = await _context.Patients
//                    .AnyAsync(p => p.NationalId == patient.NationalId);

//                if (nationalIdExists)
//                {
//                    ModelState.AddModelError(
//                        nameof(patient.NationalId),
//                        "This National ID is already registered.");
//                }
//            }

//            if (!ModelState.IsValid)
//            {
//                return View(patient);
//            }

//            _context.Patients.Add(patient);
//            await _context.SaveChangesAsync();

//            return RedirectToAction(nameof(Index));
//        }

//        [HttpGet]
//        public async Task<IActionResult> Update(int id)
//        {
//            var patient = await _context.Patients.FindAsync(id);

//            if (patient == null)
//            {
//                return NotFound();
//            }

//            return View(patient);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Update(int id, Patient patient)
//        {
//            if (id != patient.Id)
//            {
//                return NotFound();
//            }

//            if (!string.IsNullOrWhiteSpace(patient.NationalId))
//            {
//                bool nationalIdExists = await _context.Patients
//                    .AnyAsync(p =>
//                        p.NationalId == patient.NationalId &&
//                        p.Id != patient.Id);

//                if (nationalIdExists)
//                {
//                    ModelState.AddModelError(
//                        nameof(patient.NationalId),
//                        "This National ID is already registered.");
//                }
//            }

//            if (!ModelState.IsValid)
//            {
//                return View(patient);
//            }

//            var existingPatient = await _context.Patients.FindAsync(id);

//            if (existingPatient == null)
//            {
//                return NotFound();
//            }

//            existingPatient.FName = patient.FName;
//            existingPatient.LName = patient.LName;
//            existingPatient.NationalId = patient.NationalId;
//            existingPatient.Phone = patient.Phone;
//            existingPatient.Age = patient.Age;
//            existingPatient.Gender = patient.Gender;

//            await _context.SaveChangesAsync();

//            return RedirectToAction(nameof(Index));
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Delete(int id)
//        {
//            var patient = await _context.Patients.FindAsync(id);

//            if (patient == null)
//            {
//                return NotFound();
//            }

//            _context.Patients.Remove(patient);

//            await _context.SaveChangesAsync();

//            return RedirectToAction(nameof(Index));
//        }
//    }
//}
#endregion
namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
public class PatientsController : Controller
{
    private readonly IRepository<Patient> _patientRepository;

    public PatientsController(IRepository<Patient> patientRepository)
    {
        _patientRepository = patientRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? searchString, int page = 1, CancellationToken ct = default)
    {
        int pageSize = 10;

        var patients = _patientRepository.Get(tracked: false);

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            patients = patients.Where(p =>
                p.NationalId == searchString ||
                p.Phone.Contains(searchString));
        }

        int totalPatients = await patients.CountAsync(ct);
        int totalPages = (int)Math.Ceiling(totalPatients / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        page = Math.Max(1, page);

        var result = await patients
            .OrderBy(p => p.FName)
            .ThenBy(p => p.LName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.SearchString = searchString;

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
                ModelState.AddModelError(nameof(createPatientVM.NationalId), "This National ID is already registered.");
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
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Could not create the patient.";
            ModelState.AddModelError(string.Empty, "Could not create the patient.");
            return View(createPatientVM);
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Could not save the patient to the database.";
            ModelState.AddModelError(string.Empty, "Could not save the patient to the database.");
            return View(createPatientVM);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Patient created successfully";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Update(int id)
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
                ModelState.AddModelError(nameof(updatePatientVM.NationalId), "This National ID is already registered.");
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
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Could not update the patient.";
            ModelState.AddModelError(string.Empty, "Could not update the patient.");
            return View(updatePatientVM);
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Could not save patient changes to the database.";
            ModelState.AddModelError(string.Empty, "Could not save patient changes to the database.");
            return View(updatePatientVM);
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Patient updated successfully";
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
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Could not delete the patient.";
            return RedirectToAction(nameof(Index));
        }

        var savedRows = await _patientRepository.CommitAsync(ct);
        if (savedRows <= 0)
        {
            TempData[NotificationConstants.ERROR_NOTIFICATION] = "Unable to delete this patient because they have related records.";
            return RedirectToAction(nameof(Index));
        }

        TempData[NotificationConstants.SUCCESS_NOTIFICATION] = "Patient deleted successfully";
        return RedirectToAction(nameof(Index));
    }
}
