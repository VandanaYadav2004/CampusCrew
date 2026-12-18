using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // Students who are part of a project team (junction table: ProjectMembers)
    // Primary key = (ProjectId + UserId), set in AppDbContext
    public class ProjectMember
    {
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        [Required, StringLength(20)]
        public string Role { get; set; } = "Member";   // Owner / Member

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}