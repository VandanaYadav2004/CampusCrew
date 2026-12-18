namespace CampusCrew.ViewModels
{
    // Everything the Dashboard page needs, in one object.
    public class DashboardViewModel
    {
        public string StudentName { get; set; } = string.Empty;

        // Counter cards at the top (calculated by the controller)
        public int MyProjectsCount { get; set; }
        public int JoinedProjectsCount { get; set; }
        public int PendingRequestsCount { get; set; }
        public int AverageProgress { get; set; }

        public List<DashboardProjectCard> MyProjects { get; set; } = new();
        public List<DashboardProjectCard> JoinedProjects { get; set; } = new();
        public List<DashboardRequestItem> PendingRequests { get; set; } = new();
        public List<DashboardActivityItem> RecentActivity { get; set; } = new();
    }

    // One project card (used by the _ProjectCard partial view on Dashboard and Explore)
    public class DashboardProjectCard
    {
        public int ProjectId { get; set; }          // 0 = no link
        public string? OwnerName { get; set; }      // shown on Explore cards
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Status { get; set; } = "Open";      // Open / In Progress / Completed
        public int Progress { get; set; }                  // 0 to 100
        public int MembersCount { get; set; }
        public int TeamSize { get; set; }
        public List<string> Skills { get; set; } = new();
    }

    // One pending join request
    public class DashboardRequestItem
    {
        public int RequestId { get; set; }
        public int ProjectId { get; set; }
        public string PersonName { get; set; } = string.Empty;
        public string ProjectTitle { get; set; } = string.Empty;
        public string Direction { get; set; } = "Received"; // Received = someone wants to join my project
                                                            // Sent     = I asked to join someone's project
        public string Detail { get; set; } = string.Empty;

        public string Initials =>
            string.Concat(PersonName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                    .Take(2)
                                    .Select(word => char.ToUpperInvariant(word[0])));
    }

    // One line in "Recent activity"
    public class DashboardActivityItem
    {
        public string Text { get; set; } = string.Empty;
        public string TimeAgo { get; set; } = string.Empty;
    }
}