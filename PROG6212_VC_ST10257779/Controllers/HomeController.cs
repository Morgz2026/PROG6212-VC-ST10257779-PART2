using Microsoft.AspNetCore.Mvc;
namespace PROG6212_VC_ST10257779.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => View();
        public IActionResult About() => View();
        public IActionResult Error() => View();
    }
}
