using System.ComponentModel.DataAnnotations;

namespace CampusCrew.Models
{
    // Project category like Web App or Mobile App (table: Categories)
    public class Category
    {
        public int CategoryId { get; set; }   // Primary key

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public ICollection<Project> Projects { get; set; } = new List<Project>();
    }
}