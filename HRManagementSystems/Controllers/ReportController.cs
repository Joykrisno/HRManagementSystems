using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystems.Controllers
{
    public class ReportController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
