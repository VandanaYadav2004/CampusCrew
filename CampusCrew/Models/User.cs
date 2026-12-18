using Microsoft.AspNetCore.Identity.Data;
using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // One row = one registered student (table: Users)
    public class User
    {
        public int UserId { get; set; }   // Primary key, auto-number

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Email { get; set; } = string.Empty;      // made unique in AppDbContext

        [Required]
        public string PasswordHash { get; set; } = string.Empty; // never the real password

        [Required, StringLength(150)]
        public string College { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Course { get; set; } = string.Empty;

        public int? YearOfStudy { get; set; }                   // ? = optional (can be NULL)

        [StringLength(500)]
        public string? Bio { get; set; }

        [StringLength(300)]
        public string? Interests { get; set; }

        [StringLength(200)]
        public string? GitHubUrl { get; set; }

        [StringLength(200)]
        public string? LinkedInUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // ---- Navigation properties (links to other tables) ----
        public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
        public ICollection<Project> OwnedProjects { get; set; } = new List<Project>();
        public ICollection<ProjectMember> Memberships { get; set; } = new List<ProjectMember>();
        public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
    }
}