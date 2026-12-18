using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // A technical skill like C#, SQL or UI/UX Design (table: Skills)
    public class Skill
    {
        public int SkillId { get; set; }   // Primary key

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;   // made unique in AppDbContext

        public ICollection<UserSkill> UserSkills { get; set; } = new List<UserSkill>();
        public ICollection<ProjectSkill> ProjectSkills { get; set; } = new List<ProjectSkill>();
    }
}