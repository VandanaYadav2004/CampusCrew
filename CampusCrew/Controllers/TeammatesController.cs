using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Services;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    [Authorize]
    public class TeammatesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly SkillMatchingService _matcher;

        // both are given automatically by Dependency Injection
        public TeammatesController(AppDbContext db, SkillMatchingService matcher)
        {
            _db = db;
            _matcher = matcher;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Teammates/Find/5  (only the project owner)
        public async Task<IActionResult> Find(int id)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .Include(p => p.ProjectSkills).ThenInclude(ps => ps.Skill)
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            if (project.OwnerId != CurrentUserId)
                return RedirectToAction("Details", "Projects", new { id });

            // the controller stays small - the matching logic lives in the service
            var matches = await _matcher.FindMatchesAsync(id);

            var model = new FindTeammatesViewModel
            {
                ProjectId = project.ProjectId,
                ProjectTitle = project.Title,
                RequiredSkills = project.ProjectSkills.Select(ps => ps.Skill.Name).OrderBy(n => n).ToList(),
                SpotsLeft = Math.Max(0, project.TeamSize - project.Members.Count),
                Matches = matches
            };

            return View(model);
        }
    }
}