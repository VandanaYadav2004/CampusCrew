using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // A step in a project, used to calculate progress % (table: Milestones)
    public class Milestone
    {
        public int MilestoneId { get; set; }   // Primary key

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        [Required, StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? DueDate { get; set; }

        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}