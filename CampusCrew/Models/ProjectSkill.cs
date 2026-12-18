namespace CampusCrew.Models
{
    // Skills required by each project (junction table: ProjectSkills)
    // Primary key = (ProjectId + SkillId), set in AppDbContext
    public class ProjectSkill
    {
        public int ProjectId { get; set; }
        public int SkillId { get; set; }

        public Project Project { get; set; } = null!;
        public Skill Skill { get; set; } = null!;
    }
}