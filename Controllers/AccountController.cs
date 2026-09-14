using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using School_Management_System.ViewModels;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace School_Management_System.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("UserId").HasValue)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Fix 1: Case-insensitive email comparison and whitespace trimming
            string trimmedEmail = model.Email.Trim().ToLower();
            string passwordHash = HashPassword(model.Password);

            var user = _context.Users
                .Include(u => u.Role)
                .FirstOrDefault(x => x.Email.ToLower() == trimmedEmail && x.PasswordHash == passwordHash);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid Email or Password");
                return View(model);
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserName", user.FullName);
            HttpContext.Session.SetString("FullName", user.FullName);
            HttpContext.Session.SetInt32("RoleId", user.RoleId);

            string roleName = user.Role?.Name ?? user.RoleId switch
            {
                1 => "Admin",
                2 => "Teacher",
                3 => "Student",
                4 => "Parent",
                _ => "Student"
            };

            HttpContext.Session.SetString("UserRole", roleName);

            return RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string trimmedEmail = model.Email.Trim().ToLower();

            if (_context.Users.Any(x => x.Email.ToLower() == trimmedEmail))
            {
                ModelState.AddModelError("", "Email already exists");
                return View(model);
            }

            int roleId = model.UserType switch
            {
                "Student" => 3,
                "Parent" => 4,
                _ => 3
            };

            var user = new User
            {
                FullName = model.FullName,
                Email = trimmedEmail,
                Phone = model.Phone,
                PasswordHash = HashPassword(model.Password),
                CreatedAt = DateTime.Now,
                IsActive = true,
                RoleId = roleId
            };

            _context.Users.Add(user);
            _context.SaveChanges(); // Saves User first to obtain user.Id

            // CREATE LINKED ENTITIES
            if (roleId == 3) // Student
            {
                // Get first class ID, fallback to 1 if no classes exist yet
                int classId = _context.Classes.Select(c => c.Id).FirstOrDefault();
                if (classId == 0) classId = 1;

                var student = new Student
                {
                    UserId = user.Id,
                    StudentCode = $"STU-{DateTime.Now.Year}-{user.Id:D3}",
                    DateOfBirth = DateTime.Today.AddYears(-15),
                    ClassId = classId
                };
                _context.Students.Add(student);
                _context.SaveChanges();
            }
            else if (roleId == 4) // Parent
            {
                var parent = new Parent
                {
                    UserId = user.Id
                };
                _context.Parents.Add(parent);
                _context.SaveChanges();
            }

            TempData["SuccessMessage"] = "Account created successfully. Please login.";
            return RedirectToAction("Login");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}