using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using System.Linq;

namespace School_Management_System.Controllers
{
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            int? currentUserId = HttpContext.Session.GetInt32("UserId");

            if (currentUserId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _context.Users
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Id == currentUserId);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateProfile(User model)
        {
            int? currentUserId = HttpContext.Session.GetInt32("UserId");

            // Must be logged in, and can only ever update your own profile
            if (currentUserId == null || currentUserId != model.Id)
            {
                return RedirectToAction("Login", "Account");
            }

            var userInDb = _context.Users.FirstOrDefault(u => u.Id == model.Id);

            if (userInDb != null)
            {
                userInDb.FullName = model.FullName;
                userInDb.Email = model.Email;
                userInDb.Phone = model.Phone;

                _context.SaveChanges();

                // Update session state so navigation headers update immediately
                HttpContext.Session.SetString("UserName", userInDb.FullName);
                TempData["SuccessMessage"] = "Profile updated successfully!";
            }

            return RedirectToAction("Index");
        }
    }
}