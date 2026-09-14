using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace School_Management_System.Controllers
{
    public class AttendanceController : Controller
    {
        public IActionResult Index()
        {
            if (HttpContext.Session.GetInt32("UserId") == null)
                return RedirectToAction("Login", "Account");

            return View();
        }
    }
}