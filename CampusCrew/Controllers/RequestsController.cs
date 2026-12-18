using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    // Join requests: send, list, accept, reject
    [Authorize]
    public class RequestsController : Controller
    {
        private readonly AppDbContext _db;

        public RequestsController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ================= REQUESTS PAGE =================
        // GET /Requests
        public async Task<IActionResult> Index()
        {
            int me = CurrentUserId;

            // requests for projects I OWN (pending first, newest first)
            var received = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.Project.OwnerId == me)
                .OrderBy(r => r.Status == "Pending" ? 0 : 1)
                .ThenByDescending(r => r.RequestedAt)
                .Select(r => new RequestItem
                {
                    RequestId = r.JoinRequestId,
                    ProjectId = r.ProjectId,
                    ProjectTitle = r.Project.Title,
                    PersonId = r.UserId,
                    PersonName = r.User.FullName,
                    Message = r.Message,
                    Status = r.Status,
                    RequestedAt = r.RequestedAt,
                    RespondedAt = r.RespondedAt,
                    // the requester's skills that this project needs
                    MatchingSkills = r.User.UserSkills
                        .Where(us => r.Project.ProjectSkills.Any(ps => ps.SkillId == us.SkillId))
                        .Select(us => us.Skill.Name)
                        .ToList()
                })
                .ToListAsync();

            // requests I SENT
            var sent = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.UserId == me)
                .OrderBy(r => r.Status == "Pending" ? 0 : 1)
                .ThenByDescending(r => r.RequestedAt)
                .Select(r => new RequestItem
                {
                    RequestId = r.JoinRequestId,
                    ProjectId = r.ProjectId,
                    ProjectTitle = r.Project.Title,
                    PersonId = r.Project.OwnerId,
                    PersonName = r.Project.Owner.FullName,
                    Message = r.Message,
                    Status = r.Status,
                    RequestedAt = r.RequestedAt,
                    RespondedAt = r.RespondedAt
                })
                .ToListAsync();

            return View(new RequestsViewModel { Received = received, Sent = sent });
        }

        // ================= SEND =================
        // POST /Requests/Send  (form on the project details page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int projectId, string? message)
        {
            int me = CurrentUserId;

            var project = await _db.Projects
                .Include(p => p.Members)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null)
                return NotFound();

            // business rules - checked on the server, not just by hiding buttons
            string? error = null;

            if (project.OwnerId == me)
                error = "You own this project.";
            else if (project.Members.Any(m => m.UserId == me))
                error = "You are already in this team.";
            else if (project.Status == "Completed")
                error = "This project is already completed.";
            else if (project.Members.Count >= project.TeamSize)
                error = "This team is already full.";
            else if (await _db.JoinRequests.AnyAsync(r => r.ProjectId == projectId && r.UserId == me && r.Status == "Pending"))
                error = "You already have a pending request for this project.";

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Details", "Projects", new { id = projectId });
            }

            // clean the optional message (max 500 characters)
            string? cleanMessage = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
            if (cleanMessage != null && cleanMessage.Length > 500)
                cleanMessage = cleanMessage[..500];

            _db.JoinRequests.Add(new JoinRequest
            {
                ProjectId = projectId,
                UserId = me,
                Message = cleanMessage,
                Status = "Pending"
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = "Request sent! You will see the owner's reply on your Requests page.";
            return RedirectToAction("Details", "Projects", new { id = projectId });
        }

        // ================= ACCEPT =================
        // POST /Requests/Accept/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var request = await _db.JoinRequests
                .Include(r => r.User)
                .Include(r => r.Project).ThenInclude(p => p.Members)
                .FirstOrDefaultAsync(r => r.JoinRequestId == id);

            if (request == null)
                return NotFound();

            // only the project owner may answer
            if (request.Project.OwnerId != CurrentUserId)
                return RedirectToAction(nameof(Index));

            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request was already answered.";
                return RedirectToAction(nameof(Index));
            }

            if (request.Project.Members.Count >= request.Project.TeamSize)
            {
                TempData["Error"] = "Your team is full. Increase the team size (Edit project) before accepting.";
                return RedirectToAction(nameof(Index));
            }

            // 1. add the student to the team
            if (!request.Project.Members.Any(m => m.UserId == request.UserId))
                request.Project.Members.Add(new ProjectMember { UserId = request.UserId, Role = "Member" });

            // 2. mark the request as accepted
            request.Status = "Accepted";
            request.RespondedAt = DateTime.UtcNow;

            // both changes are saved together (one transaction)
            await _db.SaveChangesAsync();

            TempData["Success"] = $"{request.User.FullName} is now part of {request.Project.Title}.";
            return RedirectToAction(nameof(Index));
        }

        // ================= REJECT =================
        // POST /Requests/Reject/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _db.JoinRequests
                .Include(r => r.Project)
                .FirstOrDefaultAsync(r => r.JoinRequestId == id);

            if (request == null)
                return NotFound();

            if (request.Project.OwnerId != CurrentUserId)
                return RedirectToAction(nameof(Index));

            if (request.Status != "Pending")
            {
                TempData["Error"] = "This request was already answered.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = "Rejected";
            request.RespondedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Request rejected.";
            return RedirectToAction(nameof(Index));
        }
    }
}