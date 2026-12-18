using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // A student's request to join a project (table: JoinRequests)
    public class JoinRequest
    {
        public int JoinRequestId { get; set; }   // Primary key

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public int UserId { get; set; }          // the student asking to join
        public User User { get; set; } = null!;

        [StringLength(500)]
        public string? Message { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = "Pending";   // Pending / Accepted / Rejected

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RespondedAt { get; set; }        // empty until owner responds
    }
}