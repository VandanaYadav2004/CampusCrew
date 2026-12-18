using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    // Register, Login and Logout - now connected to SQL Server.
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;

        // Built-in ASP.NET Core tool that hashes and checks passwords safely
        private readonly PasswordHasher<User> _passwordHasher = new();

        // ASP.NET Core gives us the database automatically (Dependency Injection)
        public AccountController(AppDbContext db)
        {
            _db = db;
        }

        // ================= REGISTER =================

        // GET /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            // already logged in? go straight to the dashboard
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            return View();
        }

        // POST /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // store emails in lower case so "Riya@X.com" and "riya@x.com" are the same
            string email = model.Email.Trim().ToLowerInvariant();

            // 1. Is this email already registered?
            bool emailTaken = await _db.Users.AnyAsync(u => u.Email == email);
            if (emailTaken)
            {
                ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
                return View(model);
            }

            // 2. Create the student
            var user = new User
            {
                FullName = model.FullName.Trim(),
                Email = email,
                College = model.College.Trim(),
                Course = model.Course.Trim()
            };

            // 3. Save only the HASH of the password, never the password itself
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

            // 4. INSERT into the Users table
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            // 5. Log the new student in straight away
            await SignInUserAsync(user, rememberMe: false);

            return RedirectToAction("Index", "Dashboard");
        }

        // ================= LOGIN =================

        // GET /Account/Login
        // returnUrl = the page the student was trying to open before login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            string email = model.Email.Trim().ToLowerInvariant();

            // 1. Find the student by email
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

            // 2. Check the password against the saved hash
            var result = user == null
                ? PasswordVerificationResult.Failed
                : _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);

            if (user == null || result == PasswordVerificationResult.Failed)
            {
                // same message for both cases, so nobody can guess which emails exist
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            // hashing rules improved since this password was saved? update the hash
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
                await _db.SaveChangesAsync();
            }

            // 3. Create the login cookie
            await SignInUserAsync(user, model.RememberMe);

            // 4. Go back to the page they wanted (only if it is inside our site)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Dashboard");
        }

        // ================= LOGOUT =================

        // POST /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // ================= HELPER =================

        // Creates the login cookie with the student's id, name and email inside it
        private async Task SignInUserAsync(User user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties
            {
                IsPersistent = rememberMe   // true = stays logged in after the browser closes
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }
    }
}