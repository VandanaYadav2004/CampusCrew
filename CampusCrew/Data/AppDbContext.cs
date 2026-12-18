using CampusCrew.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Data
{
    // The bridge between our C# classes and SQL Server.
    // Each DbSet below becomes one table in CampusCrewDB.
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Skill> Skills => Set<Skill>();
        public DbSet<UserSkill> UserSkills => Set<UserSkill>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ProjectSkill> ProjectSkills => Set<ProjectSkill>();
        public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();
        public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
        public DbSet<Milestone> Milestones => Set<Milestone>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---------- 1. Unique values (no duplicates allowed) ----------
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Skill>().HasIndex(s => s.Name).IsUnique();
            modelBuilder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

            // ---------- 2. Composite primary keys (junction tables) ----------
            modelBuilder.Entity<UserSkill>().HasKey(us => new { us.UserId, us.SkillId });
            modelBuilder.Entity<ProjectSkill>().HasKey(ps => new { ps.ProjectId, ps.SkillId });
            modelBuilder.Entity<ProjectMember>().HasKey(pm => new { pm.ProjectId, pm.UserId });

            // ---------- 3. Relationships + delete rules ----------
            // Restrict = SQL Server will NOT auto-delete these rows.
            // Needed because SQL Server refuses two cascade-delete paths to one table.

            modelBuilder.Entity<Project>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.OwnedProjects)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Project>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Projects)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<JoinRequest>()
                .HasOne(j => j.User)
                .WithMany(u => u.JoinRequests)
                .HasForeignKey(j => j.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<JoinRequest>()
                .HasOne(j => j.Project)
                .WithMany(p => p.JoinRequests)
                .HasForeignKey(j => j.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);   // delete project -> its requests go too

            modelBuilder.Entity<ProjectMember>()
                .HasOne(pm => pm.User)
                .WithMany(u => u.Memberships)
                .HasForeignKey(pm => pm.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProjectMember>()
                .HasOne(pm => pm.Project)
                .WithMany(p => p.Members)
                .HasForeignKey(pm => pm.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Milestone due date stored as DATE (no time part)
            modelBuilder.Entity<Milestone>()
                .Property(m => m.DueDate)
                .HasColumnType("date");

            // ---------- 4. Starter data (seed) ----------
            modelBuilder.Entity<Skill>().HasData(
                new Skill { SkillId = 1, Name = "C#" },
                new Skill { SkillId = 2, Name = "ASP.NET Core" },
                new Skill { SkillId = 3, Name = "SQL Server" },
                new Skill { SkillId = 4, Name = "JavaScript" },
                new Skill { SkillId = 5, Name = "HTML/CSS" },
                new Skill { SkillId = 6, Name = "React" },
                new Skill { SkillId = 7, Name = "Angular" },
                new Skill { SkillId = 8, Name = "Node.js" },
                new Skill { SkillId = 9, Name = "Python" },
                new Skill { SkillId = 10, Name = "Java" },
                new Skill { SkillId = 11, Name = "Flutter" },
                new Skill { SkillId = 12, Name = "Firebase" },
                new Skill { SkillId = 13, Name = "UI/UX Design" },
                new Skill { SkillId = 14, Name = "Figma" },
                new Skill { SkillId = 15, Name = "Machine Learning" },
                new Skill { SkillId = 16, Name = "IoT" },
                new Skill { SkillId = 17, Name = "Android" },
                new Skill { SkillId = 18, Name = "PHP" }
            );

            modelBuilder.Entity<Category>().HasData(
                new Category { CategoryId = 1, Name = "Web App" },
                new Category { CategoryId = 2, Name = "Mobile App" },
                new Category { CategoryId = 3, Name = "Data / AI" },
                new Category { CategoryId = 4, Name = "IoT" },
                new Category { CategoryId = 5, Name = "Game" },
                new Category { CategoryId = 6, Name = "Desktop App" },
                new Category { CategoryId = 7, Name = "Other" }
            );
        }
    }
}