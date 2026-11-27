namespace ClinicManagementSystem.Areas.Admin.Controllers;

[Area(AreaConstants.ADMIN_CONSTANT)]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
