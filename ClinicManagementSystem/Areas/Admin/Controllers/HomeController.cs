using Microsoft.AspNetCore.Authorization;

namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
[Authorize(Roles = $"{RoleConstants.ADMIN_ROLE},{RoleConstants.RECEPTIONIST_ROLE}")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
