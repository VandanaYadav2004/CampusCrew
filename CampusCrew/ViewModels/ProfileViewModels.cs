using System.ComponentModel.DataAnnotations;

namespace CampusCrew.ViewModels
{
    // ===== Data for SHOWING a profile (Profile/Index page) =====
    public class ProfileViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string College { get; set; } = string.Empty;
        public string Course { get; set; } = string.Empty;
        public int? YearOfStudy { get; set; }
        public string? Bio { get; set; }
        public string? Interests { get; set; }
        public string? GitHubUrl { get; set; }
        public string? LinkedInUrl { get; set; }
        public DateTime MemberSince { get; set; }

        // true = the logged-in student is looking at their own profile (show Edit button)
        public bool IsOwnProfile { get; set; }

        public List<ProfileSkillItem> Skills { get; set; } = new();

        // "Vandana Yadav" -> "VY" (for the round avatar)
        public string Initials =>
            string.Concat(FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                  .Take(2)
                                  .Select(word => char.ToUpperInvariant(word[0])));
    }

    public class ProfileSkillItem
    {
        public string Name { get; set; } = string.Empty;
        public string Level { get; set; } = "Beginner";
    }

    // ===== Data for the EDIT form (Profile/Edit page) =====
    public class ProfileEditViewModel
    {
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your college name.")]
        [StringLength(150)]
        [Display(Name = "College")]
        public string College { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your course.")]
        [StringLength(100)]
        [Display(Name = "Course")]
        public string Course { get; set; } = string.Empty;

        [Range(1, 6, ErrorMessage = "Year must be between 1 and 6.")]
        [Display(Name = "Year of study")]
        public int? YearOfStudy { get; set; }

        [StringLength(500, ErrorMessage = "Bio can be at most 500 characters.")]
        [Display(Name = "About you")]
        public string? Bio { get; set; }

        [StringLength(300)]
        [Display(Name = "Interests")]
        public string? Interests { get; set; }

        [Url(ErrorMessage = "Please enter a full link starting with https://")]
        [StringLength(200)]
        [Display(Name = "GitHub profile link")]
        public string? GitHubUrl { get; set; }

        [Url(ErrorMessage = "Please enter a full link starting with https://")]
        [StringLength(200)]
        [Display(Name = "LinkedIn profile link")]
        public string? LinkedInUrl { get; set; }

        // every skill in the Skills table, with a tick if the student has it
        public List<SkillOption> Skills { get; set; } = new();
    }

    public class SkillOption
    {
        public int SkillId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
        public string Level { get; set; } = "Beginner";
    }
}