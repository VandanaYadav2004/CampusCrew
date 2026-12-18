using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // Which student has which skill (junction table: UserSkills)
    // Primary key = (UserId + SkillId), set in AppDbContext
    public class UserSkill
    {
        public int UserId { get; set; }
        public int SkillId { get; set; }

        [StringLength(20)]
        public string Level { get; set; } = "Beginner";   // Beginner / Intermediate / Advanced

        public User User { get; set; } = null!;
        public Skill Skill { get; set; } = null!;
    }
}