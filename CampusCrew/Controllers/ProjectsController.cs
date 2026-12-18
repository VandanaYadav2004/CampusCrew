using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    // Explore and Details are public. Creating a project needs login.
    public class ProjectsController : Controller
    {
        private readonly AppDbContext _db;

        public ProjectsController(AppDbContext db)
        {
            _db = db;
        }

        // logged-in student's id, or null for visitors
        private int? CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        // ================= EXPLORE =================
        // GET /Projects?search=app&categoryId=1&skillId=4
        public async Task<IActionResult> Index(string? search, int? categoryId, int? skillId)
        {
            // start with all projects, then narrow down step by step
            var query = _db.Projects.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(p => p.Title.Contains(term) || p.Description.Contains(term));
            }

            if (categoryId != null)
                query = query.Where(p => p.CategoryId == categoryId);

            if (skillId != null)
                query = query.Where(p => p.ProjectSkills.Any(ps => ps.SkillId == skillId));

            // only now does EF Core run ONE SQL query with all the filters
            var projects = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new DashboardProjectCard
                {
                    ProjectId = p.ProjectId,
                    Title = p.Title,
                    Category = p.Category.Name,
                    Status = p.Status,
                    TeamSize = p.TeamSize,
                    MembersCount = p.Members.Count(),
                    OwnerName = p.Owner.FullName,
                    Progress = p.Milestones.Any()
                        ? p.Milestones.Count(m => m.IsCompleted) * 100 / p.Milestones.Count()
                        : 0,
                    Skills = p.ProjectSkills
                        .OrderBy(ps => ps.Skill.Name)
                        .Select(ps => ps.Skill.Name)
                        .ToList()
                })
                .ToListAsync();

            var model = new ExploreViewModel
            {
                Search = search,
                CategoryId = categoryId,
                SkillId = skillId,
                Projects = projects,
                Categories = await GetCategoryItemsAsync(),
                Skills = await _db.Skills
                    .OrderBy(s => s.Name)
                    .Select(s => new SelectListItem { Value = s.SkillId.ToString(), Text = s.Name })
                    .ToListAsync()
            };

            return View(model);
        }

        // ================= CREATE =================
        // GET /Projects/Create
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ProjectCreateViewModel();
            await FillCreateListsAsync(model);
            return View(model);
        }

        // POST /Projects/Create
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectCreateViewModel model)
        {
            // keep only skill ids that really exist (never trust form data)
            var validSkillIds = await _db.Skills.Select(s => s.SkillId).ToListAsync();
            model.SelectedSkillIds = model.SelectedSkillIds
                .Where(id => validSkillIds.Contains(id))
                .Distinct()
                .ToList();

            if (model.SelectedSkillIds.Count == 0)
                ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill your project needs.");

            if (model.CategoryId != null && !await _db.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");

            if (!ModelState.IsValid)
            {
                await FillCreateListsAsync(model);   // dropdowns are empty after a POST
                return View(model);
            }

            int ownerId = CurrentUserId!.Value;

            var project = new Project
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId!.Value,
                TeamSize = model.TeamSize,
                OwnerId = ownerId,
                Status = "Open"
            };

            // required skills -> ProjectSkills table
            foreach (int skillId in model.SelectedSkillIds)
                project.ProjectSkills.Add(new ProjectSkill { SkillId = skillId });

            // the creator is automatically the first team member (decision 4)
            project.Members.Add(new ProjectMember { UserId = ownerId, Role = "Owner" });

            // ONE SaveChanges saves the project, its skills and the owner together
            _db.Projects.Add(project);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Your project is live! Next you can find teammates with the right skills.";
            return RedirectToAction(nameof(Details), new { id = project.ProjectId });
        }

        // ================= DETAILS =================
        // GET /Projects/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Owner)
                .Include(p => p.ProjectSkills).ThenInclude(ps => ps.Skill)
                .Include(p => p.Members).ThenInclude(m => m.User)
                .Include(p => p.Milestones)
                .AsSplitQuery()   // several small queries instead of one huge JOIN
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            int? me = CurrentUserId;

            var model = new ProjectDetailsViewModel
            {
                ProjectId = project.ProjectId,
                Title = project.Title,
                Description = project.Description,
                CategoryName = project.Category.Name,
                Status = project.Status,
                TeamSize = project.TeamSize,
                CreatedAt = project.CreatedAt,
                OwnerId = project.OwnerId,
                OwnerName = project.Owner.FullName,
                Skills = project.ProjectSkills.Select(ps => ps.Skill.Name).OrderBy(n => n).ToList(),
                Members = project.Members
                    .OrderByDescending(m => m.Role == "Owner")
                    .ThenBy(m => m.JoinedAt)
                    .Select(m => new TeamMemberItem { UserId = m.UserId, FullName = m.User.FullName, Role = m.Role })
                    .ToList(),
                MilestonesTotal = project.Milestones.Count,
                MilestonesDone = project.Milestones.Count(m => m.IsCompleted),
                IsLoggedIn = me != null,
                IsOwner = me == project.OwnerId,
                IsMember = me != null && project.Members.Any(m => m.UserId == me)
            };

            // join request info (only for logged-in students)
            if (me != null)
            {
                model.HasPendingRequest = await _db.JoinRequests
                    .AnyAsync(r => r.ProjectId == id && r.UserId == me && r.Status == "Pending");

                if (model.IsOwner)
                    model.PendingRequestCount = await _db.JoinRequests
                        .CountAsync(r => r.ProjectId == id && r.Status == "Pending");
            }

            return View(model);
        }

        // ================= EDIT (owner only) =================

        private static readonly string[] AllowedStatuses = { "Open", "In Progress", "Completed" };

        // GET /Projects/Edit/5
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .Include(p => p.ProjectSkills)
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            // only the owner may edit - everyone else goes back to the details page
            if (project.OwnerId != CurrentUserId)
                return RedirectToAction(nameof(Details), new { id });

            var model = new ProjectEditViewModel
            {
                ProjectId = project.ProjectId,
                Title = project.Title,
                Description = project.Description,
                CategoryId = project.CategoryId,
                TeamSize = project.TeamSize,
                Status = project.Status,
                CurrentMembers = project.Members.Count,
                SelectedSkillIds = project.ProjectSkills.Select(ps => ps.SkillId).ToList()
            };

            await FillCreateListsAsync(model);   // works because Edit inherits from Create
            return View(model);
        }

        // POST /Projects/Edit/5
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectEditViewModel model)
        {
            if (id != model.ProjectId)
                return BadRequest();

            var project = await _db.Projects
                .Include(p => p.ProjectSkills)
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            // check ownership AGAIN on save - never trust the form alone
            if (project.OwnerId != CurrentUserId)
                return RedirectToAction(nameof(Details), new { id });

            model.CurrentMembers = project.Members.Count;

            // ---- extra checks the attributes cannot do ----
            var validSkillIds = await _db.Skills.Select(s => s.SkillId).ToListAsync();
            model.SelectedSkillIds = model.SelectedSkillIds
                .Where(skillId => validSkillIds.Contains(skillId))
                .Distinct()
                .ToList();

            if (model.SelectedSkillIds.Count == 0)
                ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill your project needs.");

            if (model.CategoryId != null && !await _db.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Please choose a valid category.");

            if (!AllowedStatuses.Contains(model.Status))
                ModelState.AddModelError(nameof(model.Status), "Please choose a valid status.");

            if (model.TeamSize < project.Members.Count)
                ModelState.AddModelError(nameof(model.TeamSize),
                    $"Your team already has {project.Members.Count} members, so team size cannot be smaller.");

            if (!ModelState.IsValid)
            {
                await FillCreateListsAsync(model);
                return View(model);
            }

            // ---- update the project ----
            project.Title = model.Title.Trim();
            project.Description = model.Description.Trim();
            project.CategoryId = model.CategoryId!.Value;
            project.TeamSize = model.TeamSize;
            project.Status = model.Status;

            // ---- update required skills: remove unticked, add new ----
            var removed = project.ProjectSkills
                .Where(ps => !model.SelectedSkillIds.Contains(ps.SkillId))
                .ToList();
            _db.ProjectSkills.RemoveRange(removed);

            foreach (int skillId in model.SelectedSkillIds)
            {
                if (!project.ProjectSkills.Any(ps => ps.SkillId == skillId))
                    project.ProjectSkills.Add(new ProjectSkill { SkillId = skillId });
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = "Project updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        // ================= HELPERS =================

        private Task<List<SelectListItem>> GetCategoryItemsAsync() =>
            _db.Categories
                .OrderBy(c => c.CategoryId)
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.Name })
                .ToListAsync();

        private async Task FillCreateListsAsync(ProjectCreateViewModel model)
        {
            model.Categories = await GetCategoryItemsAsync();
            model.AllSkills = await _db.Skills
                .OrderBy(s => s.Name)
                .Select(s => new SkillChoice { SkillId = s.SkillId, Name = s.Name })
                .ToListAsync();
        }
    }
}