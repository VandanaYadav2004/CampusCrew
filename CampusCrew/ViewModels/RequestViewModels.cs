namespace CampusCrew.ViewModels
{
    // Requests page: two lists (tabs)
    public class RequestsViewModel
    {
        public List<RequestItem> Received { get; set; } = new();  // for MY projects
        public List<RequestItem> Sent { get; set; } = new();      // that I sent

        public int PendingReceivedCount => Received.Count(r => r.Status == "Pending");
        public int PendingSentCount => Sent.Count(r => r.Status == "Pending");
    }

    // One join request card
    public class RequestItem
    {
        public int RequestId { get; set; }
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; } = string.Empty;

        // Received tab: the student who asked. Sent tab: the project owner.
        public int PersonId { get; set; }
        public string PersonName { get; set; } = string.Empty;

        public string? Message { get; set; }
        public string Status { get; set; } = "Pending";   // Pending / Accepted / Rejected
        public DateTime RequestedAt { get; set; }
        public DateTime? RespondedAt { get; set; }

        // requester's skills that the project needs (Received tab only)
        public List<string> MatchingSkills { get; set; } = new();

        public string StatusClass => Status switch
        {
            "Accepted" => "cc-pill-open",
            "Rejected" => "cc-pill-rejected",
            _ => "cc-pill-inprogress"
        };

        public string Initials =>
            string.Concat(PersonName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                    .Take(2)
                                    .Select(word => char.ToUpperInvariant(word[0])));
    }
}