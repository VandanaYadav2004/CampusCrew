using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    // Milestones of a project - only team members can use this page
    [Authorize]
    public class MilestonesController : Controller
    {
        private readonly AppDbContext _db;

        public MilestonesController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ================= LIST =================
        // GET /Milestones/Index/5   (5 = project id)
        public async Task<IActionResult> Index(int id)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .Include(p => p.Members)
                .Include(p => p.Milestones)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            int me = CurrentUserId;

            // not in the team? go back to the public details page
            if (!project.Members.Any(m => m.UserId == me))
                return RedirectToAction("Details", "Projects", new { id });

            var today = DateTime.Today;

            var model = new ProgressViewModel
            {
                ProjectId = project.ProjectId,
                ProjectTitle = project.Title,
                Status = project.Status,
                IsOwner = project.OwnerId == me,
                // order: unfinished first (earliest due date first), then finished
                Milestones = project.Milestones
                    .OrderBy(m => m.IsCompleted)
                    .ThenBy(m => m.DueDate ?? DateTime.MaxValue)
                    .ThenBy(m => m.MilestoneId)
                    .Select(m => new MilestoneItem
                    {
                        MilestoneId = m.MilestoneId,
                        Title = m.Title,
                        DueDate = m.DueDate,
                        IsCompleted = m.IsCompleted,
                        CompletedAt = m.CompletedAt,
                        IsOverdue = !m.IsCompleted && m.DueDate != null && m.DueDate.Value.Date < today
                    })
                    .ToList()
            };

            return View(model);
        }

        // ================= ADD =================
        // POST /Milestones/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int projectId, string? title, DateTime? dueDate)
        {
            bool isMember = await _db.ProjectMembers
                .AnyAsync(m => m.ProjectId == projectId && m.UserId == CurrentUserId);

            if (!isMember)
                return RedirectToAction("Details", "Projects", new { id = projectId });

            string cleanTitle = (title ?? string.Empty).Trim();

            if (cleanTitle.Length == 0)
                TempData["Error"] = "Please enter a milestone title.";
            else if (cleanTitle.Length > 120)
                TempData["Error"] = "Milestone title can be at most 120 characters.";
            else
            {
                _db.Milestones.Add(new Milestone
                {
                    ProjectId = projectId,
                    Title = cleanTitle,
                    DueDate = dueDate?.Date
                });
                await _db.SaveChangesAsync();
                TempData["Success"] = "Milestone added.";
            }

            return RedirectToAction(nameof(Index), new { id = projectId });
        }

        // ================= TICK / UNTICK =================
        // POST /Milestones/Toggle/12
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var milestone = await _db.Milestones
                .Include(m => m.Project).ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(m => m.MilestoneId == id);

            if (milestone == null)
                return NotFound();

            if (!milestone.Project.Members.Any(m => m.UserId == CurrentUserId))
                return RedirectToAction("Details", "Projects", new { id = milestone.ProjectId });

            milestone.IsCompleted = !milestone.IsCompleted;
            milestone.CompletedAt = milestone.IsCompleted ? DateTime.UtcNow : null;
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { id = milestone.ProjectId });
        }

        // ================= DELETE (owner only) =================
        // POST /Milestones/Delete/12
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var milestone = await _db.Milestones
                .Include(m => m.Project)
                .FirstOrDefaultAsync(m => m.MilestoneId == id);

            if (milestone == null)
                return NotFound();

            if (milestone.Project.OwnerId != CurrentUserId)
                return RedirectToAction(nameof(Index), new { id = milestone.ProjectId });

            _db.Milestones.Remove(milestone);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Milestone deleted.";
            return RedirectToAction(nameof(Index), new { id = milestone.ProjectId });
        }
    }
}