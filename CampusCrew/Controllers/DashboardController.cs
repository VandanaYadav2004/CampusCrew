using System.Security.Claims;
using CampusCrew.Data;
using CampusCrew.Models;
using CampusCrew.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Controllers
{
    // Student dashboard - everything here comes from SQL Server.
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;

        public DashboardController(AppDbContext db)
        {
            _db = db;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET /Dashboard
        public async Task<IActionResult> Index()
        {
            int me = CurrentUserId;

            // ---------- 1. Projects ----------
            var myProjects = await ToProjectCards(
                _db.Projects.Where(p => p.OwnerId == me)).ToListAsync();

            var joinedProjects = await ToProjectCards(
                _db.Projects.Where(p => p.OwnerId != me && p.Members.Any(m => m.UserId == me))).ToListAsync();

            // ---------- 2. Pending requests ----------
            // someone wants to join MY project
            var received = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.Status == "Pending" && r.Project.OwnerId == me)
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new DashboardRequestItem
                {
                    RequestId = r.JoinRequestId,
                    ProjectId = r.ProjectId,
                    PersonName = r.User.FullName,
                    ProjectTitle = r.Project.Title,
                    Direction = "Received",
                    Detail = r.Message ?? "No message"
                })
                .ToListAsync();

            // I asked to join someone else's project
            var sent = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.Status == "Pending" && r.UserId == me)
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new DashboardRequestItem
                {
                    RequestId = r.JoinRequestId,
                    ProjectId = r.ProjectId,
                    PersonName = r.Project.Owner.FullName,
                    ProjectTitle = r.Project.Title,
                    Direction = "Sent",
                    Detail = "Waiting for " + r.Project.Owner.FullName + "'s reply"
                })
                .ToListAsync();

            // keep long messages short on the dashboard
            foreach (var item in received.Where(r => r.Detail.Length > 70))
                item.Detail = item.Detail[..70] + "...";

            // ---------- 3. Recent activity (collected from 5 places) ----------
            var activity = new List<(DateTime When, string Text)>();

            var completedMilestones = await _db.Milestones
                .AsNoTracking()
                .Where(m => m.IsCompleted && m.CompletedAt != null
                            && m.Project.Members.Any(pm => pm.UserId == me))
                .OrderByDescending(m => m.CompletedAt)
                .Take(10)
                .Select(m => new { m.Title, Project = m.Project.Title, When = m.CompletedAt!.Value })
                .ToListAsync();
            activity.AddRange(completedMilestones.Select(m =>
                (m.When, $"Milestone \"{m.Title}\" completed in {m.Project}")));

            var requestsToMe = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.Project.OwnerId == me)
                .OrderByDescending(r => r.RequestedAt)
                .Take(10)
                .Select(r => new { Name = r.User.FullName, Project = r.Project.Title, When = r.RequestedAt })
                .ToListAsync();
            activity.AddRange(requestsToMe.Select(r =>
                (r.When, $"{r.Name} requested to join {r.Project}")));

            var myAnsweredRequests = await _db.JoinRequests
                .AsNoTracking()
                .Where(r => r.UserId == me && r.RespondedAt != null)
                .OrderByDescending(r => r.RespondedAt)
                .Take(10)
                .Select(r => new { Project = r.Project.Title, r.Status, When = r.RespondedAt!.Value })
                .ToListAsync();
            activity.AddRange(myAnsweredRequests.Select(r =>
                (r.When, $"Your request to join {r.Project} was {r.Status.ToLower()}")));

            var joinedTeams = await _db.ProjectMembers
                .AsNoTracking()
                .Where(pm => pm.UserId == me && pm.Role == "Member")
                .OrderByDescending(pm => pm.JoinedAt)
                .Take(10)
                .Select(pm => new { Project = pm.Project.Title, When = pm.JoinedAt })
                .ToListAsync();
            activity.AddRange(joinedTeams.Select(j =>
                (j.When, $"You joined {j.Project}")));

            var createdProjects = await _db.Projects
                .AsNoTracking()
                .Where(p => p.OwnerId == me)
                .OrderByDescending(p => p.CreatedAt)
                .Take(10)
                .Select(p => new { p.Title, When = p.CreatedAt })
                .ToListAsync();
            activity.AddRange(createdProjects.Select(p =>
                (p.When, $"You created {p.Title}")));

            // ---------- 4. Build the page model ----------
            var allProjects = myProjects.Concat(joinedProjects).ToList();

            var model = new DashboardViewModel
            {
                StudentName = (User.Identity?.Name ?? "Student").Split(' ')[0],
                MyProjects = myProjects,
                JoinedProjects = joinedProjects,
                PendingRequests = received.Concat(sent).ToList(),
                RecentActivity = activity
                    .OrderByDescending(a => a.When)
                    .Take(6)
                    .Select(a => new DashboardActivityItem { Text = a.Text, TimeAgo = TimeAgo(a.When) })
                    .ToList(),
                MyProjectsCount = myProjects.Count,
                JoinedProjectsCount = joinedProjects.Count,
                PendingRequestsCount = received.Count + sent.Count,
                AverageProgress = allProjects.Count == 0
                    ? 0
                    : (int)Math.Round(allProjects.Average(p => p.Progress))
            };

            return View(model);
        }

        // ================= HELPERS =================

        // turns a list of projects into card data (same shape as the Explore page)
        private static IQueryable<DashboardProjectCard> ToProjectCards(IQueryable<Project> projects) =>
            projects
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new DashboardProjectCard
                {
                    ProjectId = p.ProjectId,
                    Title = p.Title,
                    Category = p.Category.Name,
                    Status = p.Status,
                    TeamSize = p.TeamSize,
                    MembersCount = p.Members.Count(),
                    Progress = p.Milestones.Any()
                        ? p.Milestones.Count(m => m.IsCompleted) * 100 / p.Milestones.Count()
                        : 0,
                    Skills = p.ProjectSkills
                        .OrderBy(ps => ps.Skill.Name)
                        .Select(ps => ps.Skill.Name)
                        .ToList()
                });

        // "2 hours ago", "Yesterday", "3 days ago" ...
        private static string TimeAgo(DateTime utcTime)
        {
            var gap = DateTime.UtcNow - utcTime;

            if (gap.TotalMinutes < 1) return "Just now";
            if (gap.TotalMinutes < 60) return $"{(int)gap.TotalMinutes} min ago";
            if (gap.TotalHours < 24) return (int)gap.TotalHours == 1 ? "1 hour ago" : $"{(int)gap.TotalHours} hours ago";
            if (gap.TotalDays < 2) return "Yesterday";
            if (gap.TotalDays < 7) return $"{(int)gap.TotalDays} days ago";
            return utcTime.ToLocalTime().ToString("dd MMM yyyy");
        }
    }
}