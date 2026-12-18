namespace CampusCrew.ViewModels
{
    // Find Teammates page
    public class FindTeammatesViewModel
    {
        public int ProjectId { get; set; }
        public string ProjectTitle { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new();
        public int SpotsLeft { get; set; }
        public List<TeammateMatch> Matches { get; set; } = new();
    }

    // One matching student
    public class TeammateMatch
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string College { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;

        public List<MatchedSkillItem> MatchedSkills { get; set; } = new();  // skills the project needs
        public List<string> OtherSkills { get; set; } = new();              // extra skills they also have

        public int RequiredCount { get; set; }   // how many skills the project needs

        // calculated, never stored
        public int MatchPercent =>
            RequiredCount == 0 ? 0 : MatchedSkills.Count * 100 / RequiredCount;

        // tie-breaker: Advanced = 3, Intermediate = 2, Beginner = 1
        public int LevelScore =>
            MatchedSkills.Sum(s => s.Level switch
            {
                "Advanced" => 3,
                "Intermediate" => 2,
                _ => 1
            });

        public string Initials =>
            string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                  .Take(2)
                                  .Select(word => char.ToUpperInvariant(word[0])));
    }

    public class MatchedSkillItem
    {
        public string Name { get; set; } = string.Empty;
        public string Level { get; set; } = "Beginner";
    }
}