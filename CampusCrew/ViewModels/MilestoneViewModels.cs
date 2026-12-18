namespace CampusCrew.ViewModels
{
    // Milestones page of one project
    public class ProgressViewModel
    {
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; } = string.Empty;
        public string Status { get; set; } = "Open";
        public bool IsOwner { get; set; }

        public List<MilestoneItem> Milestones { get; set; } = new();

        // calculated, never stored
        public int Total => Milestones.Count;
        public int Done => Milestones.Count(m => m.IsCompleted);
        public int Progress => Total == 0 ? 0 : Done * 100 / Total;
    }

    public class MilestoneItem
    {
        public int MilestoneId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsOverdue { get; set; }   // not done and due date has passed
    }
}