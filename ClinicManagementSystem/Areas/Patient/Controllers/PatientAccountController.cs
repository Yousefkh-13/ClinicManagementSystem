namespace ClinicManagementSystem.Areas.PatientPortal.Controllers;

// Only pages that access a patient file need account and profile services.
public abstract class PatientAccountController(
    UserManager<ApplicationUser> users, IRepository<Models.Patient> patients) : PortalController
{
    protected const string ProfileClaim = "clinic:patient-id";
    protected UserManager<ApplicationUser> Users => users;
    protected IRepository<Models.Patient> Patients => patients;

    // Read the current Identity store, not an old cookie or the appointment creator.
    // A missing link permits first booking. An invalid link must fail closed.
    protected async Task<(ApplicationUser? Account, int? PatientId)> ProfileAsync(CancellationToken ct)
    {
        var account = await users.GetUserAsync(User);
        if (account == null) return (null, null);

        var links = (await users.GetClaimsAsync(account)).Where(c => c.Type == ProfileClaim).ToList();
        if (links.Count == 0) return (account, null);
        if (links.Count != 1 || !int.TryParse(links[0].Value, out int id) ||
            id <= 0 || links[0].Value != id.ToString())
            return (null, null);

        var owners = await users.GetUsersForClaimAsync(links[0]);
        if (owners.Count != 1 || owners[0].Id != account.Id ||
            !await patients.Get(p => p.Id == id, tracked: false).AnyAsync(ct))
            return (null, null);

        return (account, id);
    }
}
