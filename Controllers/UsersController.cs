using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using School_Management_System.Data;
using School_Management_System.Models;
using System.Security.Cryptography;
using System.Text;

namespace School_Management_System.Controllers
{
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==========================
        // Users List
        // ==========================
        public async Task<IActionResult> Index(string? search)
        {
            var users = _context.Users
                .Include(u => u.Role)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                users = users.Where(u =>
                    u.FullName.Contains(search) ||
                    u.Email.Contains(search));
            }

            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.ActiveUsers = await _context.Users.CountAsync(x => x.IsActive);

            ViewBag.Admins = await _context.Users
                .Include(x => x.Role)
                .CountAsync(x => x.Role.Name == "Admin");

            ViewBag.Teachers = await _context.Users
                .Include(x => x.Role)
                .CountAsync(x => x.Role.Name == "Teacher");

            return View(await users.ToListAsync());
        }

        // ==========================
        // Create
        // ==========================
        public IActionResult Create()
        {
            ViewBag.RoleId = new SelectList(
                _context.Roles.ToList(),
                "Id",
                "Name"
            );

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User user)
        {
            ModelState.Remove("Role");

            if (ModelState.IsValid)
            {
                user.CreatedAt = DateTime.Now;

                if (string.IsNullOrWhiteSpace(user.PasswordHash))
                {
                    user.PasswordHash = HashPassword("TempPassword123");
                }
                else
                {
                    user.PasswordHash = HashPassword(user.PasswordHash);
                }

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "User added successfully.";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.RoleId = new SelectList(
                _context.Roles.ToList(),
                "Id",
                "Name",
                user.RoleId
            );

            return View(user);
        }

        // ==========================
        // Edit
        // ==========================
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            // لا نعرض الـ Hash داخل الفورم
            user.PasswordHash = "";

            ViewBag.RoleId = new SelectList(
                _context.Roles.ToList(),
                "Id",
                "Name",
                user.RoleId
            );

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, User user)
        {
            if (id != user.Id)
                return NotFound();

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(x => x.Id == id);

            if (existingUser == null)
                return NotFound();

            existingUser.FullName = user.FullName;
            existingUser.Email = user.Email;
            existingUser.Phone = user.Phone;
            existingUser.RoleId = user.RoleId;
            existingUser.IsActive = user.IsActive;

            // تحديث الباسورد فقط لو تم إدخاله
            if (!string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                existingUser.PasswordHash =
                    HashPassword(user.PasswordHash);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "User updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================
        // Delete
        // ==========================
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);

            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "User deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================
        // Password Hashing
        // ==========================
        private string HashPassword(string password)
        {
            using var sha = SHA256.Create();

            var bytes = sha.ComputeHash(
                Encoding.UTF8.GetBytes(password)
            );

            return Convert.ToBase64String(bytes);
        }
    }
}