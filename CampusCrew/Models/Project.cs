using Microsoft.AspNetCore.Identity.Data;
using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // A project idea posted by a student (table: Projects)
    public class Project
    {
        public int ProjectId { get; set; }   // Primary key

        [Required, StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required, StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        // Foreign key -> Categories
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        // Foreign key -> Users (the student who created the project)
        public int OwnerId { get; set; }
        public User Owner { get; set; } = null!;

        [Range(2, 10)]
        public int TeamSize { get; set; } = 4;

        [Required, StringLength(20)]
        public string Status { get; set; } = "Open";   // Open / In Progress / Completed

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<ProjectSkill> ProjectSkills { get; set; } = new List<ProjectSkill>();
        public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
        public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
        public ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();
    }
}