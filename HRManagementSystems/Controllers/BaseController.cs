using HRManagementSystems.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HRManagementSystems.Controllers
{
    public class BaseController : Controller
    {
        protected readonly CompanyInfo _companyInfo;

        public BaseController(IOptions<CompanyInfo> companyInfo)
        {
            _companyInfo = companyInfo.Value;
        }
        //public IActionResult Index()
        //{
        //    return View();
        //}
        protected CompanyInfo GetCompanyInfo()
        {
            return _companyInfo;
        }
    }
}
