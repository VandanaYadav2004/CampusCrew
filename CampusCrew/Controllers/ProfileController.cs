using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    [Authorize]   // only logged-in students
    public class ProfileController : Controller
    {
        private readonly AppDbContext _db;
        private static readonly string[] AllowedLevels = { "Beginner", "Intermediate", "Advanced" };

        public ProfileController(AppDbContext db)
        {
            _db = db;
        }

        // the logged-in student's id, read from the login cookie
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ================= VIEW PROFILE =================
        // GET /Profile            -> my own profile
        // GET /Profile/Index/5    -> student number 5's profile
        public async Task<IActionResult> Index(int? id)
        {
            int userId = id ?? CurrentUserId;

            var user = await _db.Users
                .Include(u => u.UserSkills)
                    .ThenInclude(us => us.Skill)   // also load the skill names
                .AsNoTracking()                    // read-only, a bit faster
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                if (id == null) return await SignOutAndGoToLogin();
                return NotFound();
            }

            var model = new ProfileViewModel
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                College = user.College,
                Course = user.Course,
                YearOfStudy = user.YearOfStudy,
                Bio = user.Bio,
                Interests = user.Interests,
                GitHubUrl = user.GitHubUrl,
                LinkedInUrl = user.LinkedInUrl,
                MemberSince = user.CreatedAt,
                IsOwnProfile = user.UserId == CurrentUserId,
                Skills = user.UserSkills
                    .OrderBy(us => us.Skill.Name)
                    .Select(us => new ProfileSkillItem { Name = us.Skill.Name, Level = us.Level })
                    .ToList()
            };

            return View(model);
        }

        // ================= EDIT PROFILE =================
        // GET /Profile/Edit -> form filled with current details
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _db.Users
                .Include(u => u.UserSkills)
                .FirstOrDefaultAsync(u => u.UserId == CurrentUserId);

            if (user == null) return await SignOutAndGoToLogin();

            var allSkills = await _db.Skills.OrderBy(s => s.Name).ToListAsync();

            var model = new ProfileEditViewModel
            {
                FullName = user.FullName,
                College = user.College,
                Course = user.Course,
                YearOfStudy = user.YearOfStudy,
                Bio = user.Bio,
                Interests = user.Interests,
                GitHubUrl = user.GitHubUrl,
                LinkedInUrl = user.LinkedInUrl,
                Skills = allSkills.Select(skill =>
                {
                    var mine = user.UserSkills.FirstOrDefault(us => us.SkillId == skill.SkillId);
                    return new SkillOption
                    {
                        SkillId = skill.SkillId,
                        Name = skill.Name,
                        IsSelected = mine != null,
                        Level = mine?.Level ?? "Beginner"
                    };
                }).ToList()
            };

            return View(model);
        }

        // POST /Profile/Edit -> save the changes
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _db.Users
                .Include(u => u.UserSkills)
                .FirstOrDefaultAsync(u => u.UserId == CurrentUserId);

            if (user == null) return await SignOutAndGoToLogin();

            // 1. Update the details
            user.FullName = model.FullName.Trim();
            user.College = model.College.Trim();
            user.Course = model.Course.Trim();
            user.YearOfStudy = model.YearOfStudy;
            user.Bio = Clean(model.Bio);
            user.Interests = Clean(model.Interests);
            user.GitHubUrl = Clean(model.GitHubUrl);
            user.LinkedInUrl = Clean(model.LinkedInUrl);

            // 2. Update the skills (add new, change level, remove unticked)
            var validSkillIds = await _db.Skills.Select(s => s.SkillId).ToListAsync();

            foreach (var option in model.Skills)
            {
                var existing = user.UserSkills.FirstOrDefault(us => us.SkillId == option.SkillId);
                string level = AllowedLevels.Contains(option.Level) ? option.Level : "Beginner";

                if (option.IsSelected && validSkillIds.Contains(option.SkillId))
                {
                    if (existing == null)
                        user.UserSkills.Add(new UserSkill { SkillId = option.SkillId, Level = level });
                    else
                        existing.Level = level;
                }
                else if (existing != null)
                {
                    _db.UserSkills.Remove(existing);
                }
            }

            await _db.SaveChangesAsync();

            // 3. Name may have changed -> refresh the login cookie so the dashboard shows the new name
            await RefreshLoginCookieAsync(user);

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ================= HELPERS =================

        // empty text -> NULL in the database, otherwise trimmed text
        private static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // the account no longer exists (e.g. database was reset) -> log out safely
        private async Task<IActionResult> SignOutAndGoToLogin()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        private async Task RefreshLoginCookieAsync(User user)
        {
            var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Email, user.Email)
            };

            var principal = new ClaimsPrincipal(
                new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                current.Properties ?? new AuthenticationProperties());
        }
    }
}