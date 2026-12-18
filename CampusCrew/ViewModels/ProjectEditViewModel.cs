using System.ComponentModel.DataAnnotations;

namespace CampusCrew.ViewModels
{
    // Edit form = everything from the Create form + id, status and member count.
    // ": ProjectCreateViewModel" means it INHERITS all those fields and rules.
    public class ProjectEditViewModel : ProjectCreateViewModel
    {
        public int ProjectId { get; set; }

        [Required(ErrorMessage = "Please choose a status.")]
        [Display(Name = "Status")]
        public string Status { get; set; } = "Open";

        // how many students are already in the team (team size cannot go below this)
        public int CurrentMembers { get; set; }
    }
}