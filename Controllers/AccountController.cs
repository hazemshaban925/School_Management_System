using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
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
        private readonly PasswordHasher<User> _passwordHasher = new PasswordHasher<User>();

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

            // Case-insensitive email comparison and whitespace trimming
            string trimmedEmail = model.Email.Trim().ToLower();

            var user = _context.Users
                .Include(u => u.Role)
                .FirstOrDefault(x => x.Email.ToLower() == trimmedEmail);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid Email or Password");
                return View(model);
            }

            // 1. Try verifying with the new PasswordHasher (for Sara and new accounts)
            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);

            bool isPasswordValid = (verificationResult == PasswordVerificationResult.Success);

            // 2. Fallback: If that fails, check if it's an old account using the old SHA256 hash format
            if (!isPasswordValid)
            {
                string oldSha256Hash = HashPassword(model.Password);
                if (user.PasswordHash == oldSha256Hash)
                {
                    isPasswordValid = true;

                    // Optional (Self-Healing): Automatically upgrade old SHA256 password to the new secure PasswordHasher format!
                    user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
                    _context.SaveChanges();
                }
            }

            if (!isPasswordValid)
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
                CreatedAt = DateTime.Now,
                IsActive = true,
                RoleId = roleId
            };

            // Hash password securely using PasswordHasher
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            _context.Users.Add(user);
            _context.SaveChanges(); // Saves User first to obtain user.Id

            // CREATE LINKED ENTITIES
            if (roleId == 3) // Student
            {
                var student = new Student
                {
                    UserId = user.Id,
                    StudentCode = $"STU-{DateTime.Now.Year}-{user.Id:D3}",
                    DateOfBirth = DateTime.Today.AddYears(-15),
                    ClassId = null // Starts unassigned so the admin can link them later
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

        // Old SHA256 helper retained purely for backward compatibility with older accounts
        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}