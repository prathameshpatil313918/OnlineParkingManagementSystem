using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineParkingManagementSystem.Data;
using OnlineParkingManagementSystem.Models;
using OnlineParkingManagementSystem.ViewModels;
using System.Security.Claims;

namespace OnlineParkingManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            bool emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == model.Email.ToLower())
                || await _context.Admins.AnyAsync(a => a.Email.ToLower() == model.Email.ToLower())
                || await _context.TicketCheckers.AnyAsync(tc => tc.Email.ToLower() == model.Email.ToLower());

            if (emailExists)
            {
                ModelState.AddModelError("Email", "An account with this email address already exists.");
                return View(model);
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);

            var user = new User
            {
                Name = model.Name.Trim(),
                Email = model.Email.Trim().ToLower(),
                MobileNumber = model.MobileNumber.Trim(),
                PasswordHash = passwordHash,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registration successful! You can now log in to your account.";
            return RedirectToAction("Login", "Account");
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Dashboard", "Admin");
                if (User.IsInRole("TicketChecker"))
                    return RedirectToAction("Index", "TicketChecker");
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string normalizedEmail = model.Email.Trim().ToLower();

            // 1. Check if user is Admin
            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Email.ToLower() == normalizedEmail);
            if (admin != null)
            {
                if (BCrypt.Net.BCrypt.Verify(model.Password, admin.PasswordHash))
                {
                    await SignInUserAsync(admin.AdminId.ToString(), admin.Name, admin.Email, "Admin", model.RememberMe);
                    TempData["SuccessMessage"] = $"Welcome back, Admin {admin.Name}!";
                    return RedirectToAction("Dashboard", "Admin");
                }
            }

            // 2. Check if user is TicketChecker
            var checker = await _context.TicketCheckers.FirstOrDefaultAsync(tc => tc.Email.ToLower() == normalizedEmail);
            if (checker != null)
            {
                if (!checker.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Your account is deactivated. Please contact the administrator.");
                    return View(model);
                }

                if (BCrypt.Net.BCrypt.Verify(model.Password, checker.PasswordHash))
                {
                    await SignInUserAsync(checker.TicketCheckerId.ToString(), checker.Name, checker.Email, "TicketChecker", model.RememberMe);
                    TempData["SuccessMessage"] = $"Welcome back, {checker.Name}!";
                    return RedirectToAction("Index", "TicketChecker");
                }
            }

            // 3. Check if normal User / Customer
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
            if (user != null)
            {
                if (BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                {
                    await SignInUserAsync(user.UserId.ToString(), user.Name, user.Email, "User", model.RememberMe);
                    TempData["SuccessMessage"] = $"Welcome back, {user.Name}!";

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }
            }

            ModelState.AddModelError(string.Empty, "Invalid email address or password.");
            return View(model);
        }

        // Helper to sign in user and generate secure auth cookie
        private async Task SignInUserAsync(string userId, string name, string email, string role, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            // Store basic user info in session
            HttpContext.Session.SetString("UserId", userId);
            HttpContext.Session.SetString("UserName", name);
            HttpContext.Session.SetString("UserRole", role);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Login", "Account");
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
