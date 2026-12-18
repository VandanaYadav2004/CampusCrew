using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusCrew.ViewModels
{
    // ===== Create Project form =====
    public class ProjectCreateViewModel
    {
        [Required(ErrorMessage = "Please give your project a title.")]
        [StringLength(120, MinimumLength = 5, ErrorMessage = "Title must be 5 to 120 characters.")]
        [Display(Name = "Project title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please describe your project.")]
        [StringLength(2000, MinimumLength = 20, ErrorMessage = "Description must be 20 to 2000 characters.")]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a category.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Range(2, 10, ErrorMessage = "Team size must be between 2 and 10.")]
        [Display(Name = "Team size")]
        public int TeamSize { get; set; } = 4;

        // ids of the ticked skills
        public List<int> SelectedSkillIds { get; set; } = new();

        // lists used to draw the form (filled by the controller)
        public List<SelectListItem> Categories { get; set; } = new();
        public List<SkillChoice> AllSkills { get; set; } = new();
    }

    public class SkillChoice
    {
        public int SkillId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    // ===== Explore page (search + filters + results) =====
    public class ExploreViewModel
    {
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public int? SkillId { get; set; }

        public List<DashboardProjectCard> Projects { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Skills { get; set; } = new();

        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(Search) || CategoryId != null || SkillId != null;
    }

    // ===== Project Details page =====
    public class ProjectDetailsViewModel
    {
        public int ProjectId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Status { get; set; } = "Open";
        public int TeamSize { get; set; }
        public DateTime CreatedAt { get; set; }

        public int OwnerId { get; set; }
        public string OwnerName { get; set; } = string.Empty;

        public List<string> Skills { get; set; } = new();
        public List<TeamMemberItem> Members { get; set; } = new();

        public int MilestonesTotal { get; set; }
        public int MilestonesDone { get; set; }

        // who is looking at the page?
        public bool IsLoggedIn { get; set; }
        public bool IsOwner { get; set; }
        public bool IsMember { get; set; }
        public bool HasPendingRequest { get; set; }   // I already asked to join
        public int PendingRequestCount { get; set; }  // owner: requests waiting for a reply

        // calculated, never stored
        public int Progress => MilestonesTotal == 0 ? 0 : MilestonesDone * 100 / MilestonesTotal;
        public int SpotsLeft => Math.Max(0, TeamSize - Members.Count);
    }

    public class TeamMemberItem
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = "Member";

        public string Initials =>
            string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                  .Take(2)
                                  .Select(word => char.ToUpperInvariant(word[0])));
    }
}