using CampusCrew.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Data
{
    // Adds realistic demo students, projects, milestones and requests
    // so the app looks alive during a demo. Runs only in Development, and only once.
    public static class DbSeeder
    {
        public const string DemoPassword = "Demo@1234";

        public static async Task SeedDemoDataAsync(AppDbContext db)
        {
            // already seeded? do nothing
            if (await db.Users.AnyAsync(u => u.Email == "arjun@campuscrew.demo"))
                return;

            // look up the ids of the seeded skills and categories by name
            var skillIds = await db.Skills.ToDictionaryAsync(s => s.Name, s => s.SkillId);
            var categoryIds = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.CategoryId);

            var hasher = new PasswordHasher<User>();
            var now = DateTime.UtcNow;

            // ---------- helper: one demo student ----------
            User Student(string name, string email, string course, int year, string bio,
                         string interests, int joinedDaysAgo, params (string Skill, string Level)[] skills)
            {
                var user = new User
                {
                    FullName = name,
                    Email = email,
                    College = "Sunrise Institute of Technology",
                    Course = course,
                    YearOfStudy = year,
                    Bio = bio,
                    Interests = interests,
                    CreatedAt = now.AddDays(-joinedDaysAgo)
                };
                user.PasswordHash = hasher.HashPassword(user, DemoPassword);

                foreach (var (skill, level) in skills)
                    user.UserSkills.Add(new UserSkill { SkillId = skillIds[skill], Level = level });

                return user;
            }

            // ---------- helper: one demo project (owner joins as Owner) ----------
            Project NewProject(string title, string description, string category, User owner,
                               int teamSize, string status, int createdDaysAgo, params string[] skills)
            {
                var project = new Project
                {
                    Title = title,
                    Description = description,
                    CategoryId = categoryIds[category],
                    Owner = owner,
                    TeamSize = teamSize,
                    Status = status,
                    CreatedAt = now.AddDays(-createdDaysAgo)
                };

                foreach (var skill in skills)
                    project.ProjectSkills.Add(new ProjectSkill { SkillId = skillIds[skill] });

                project.Members.Add(new ProjectMember { User = owner, Role = "Owner", JoinedAt = project.CreatedAt });
                return project;
            }

            void AddMember(Project project, User student, int joinedDaysAgo) =>
                project.Members.Add(new ProjectMember { User = student, Role = "Member", JoinedAt = now.AddDays(-joinedDaysAgo) });

            void AddMilestone(Project project, string title, int dueInDays, int? completedDaysAgo) =>
                project.Milestones.Add(new Milestone
                {
                    Title = title,
                    DueDate = now.Date.AddDays(dueInDays),
                    IsCompleted = completedDaysAgo != null,
                    CompletedAt = completedDaysAgo == null ? null : now.AddDays(-completedDaysAgo.Value)
                });

            // ================= STUDENTS =================
            var arjun = Student("Arjun Mehta", "arjun@campuscrew.demo", "MCA", 2,
                "Backend developer who enjoys building clean APIs with .NET.", "Web APIs, databases", 40,
                ("C#", "Advanced"), ("ASP.NET Core", "Advanced"), ("SQL Server", "Intermediate"));

            var riya = Student("Riya Sharma", "riya@campuscrew.demo", "BSc IT", 3,
                "UI/UX designer who turns ideas into simple, friendly screens.", "Design systems, user research", 35,
                ("UI/UX Design", "Advanced"), ("Figma", "Advanced"), ("HTML/CSS", "Intermediate"), ("JavaScript", "Beginner"));

            var priya = Student("Priya Nair", "priya@campuscrew.demo", "MSc Data Science", 1,
                "Loves turning data into useful predictions.", "Machine learning, analytics", 30,
                ("Python", "Advanced"), ("Machine Learning", "Intermediate"), ("SQL Server", "Beginner"));

            var karan = Student("Karan Singh", "karan@campuscrew.demo", "BE Computer", 4,
                "Mobile developer building cross-platform apps with Flutter.", "Mobile apps, maps", 28,
                ("Flutter", "Advanced"), ("Firebase", "Intermediate"), ("Android", "Intermediate"));

            var neha = Student("Neha Gupta", "neha@campuscrew.demo", "MCA", 2,
                "Frontend developer who likes fast, responsive web apps.", "React, web performance", 25,
                ("JavaScript", "Advanced"), ("React", "Advanced"), ("Node.js", "Intermediate"), ("HTML/CSS", "Advanced"));

            var rohit = Student("Rohit Verma", "rohit@campuscrew.demo", "BE Electronics", 3,
                "Hardware and IoT enthusiast who connects sensors to the cloud.", "IoT, embedded systems", 45,
                ("Java", "Intermediate"), ("IoT", "Advanced"), ("Python", "Intermediate"), ("Android", "Beginner"));

            db.Users.AddRange(arjun, riya, priya, karan, neha, rohit);

            // ================= PROJECTS =================
            var canteen = NewProject("Smart Canteen Pre-order App",
                "Students order food from the college canteen before the break and skip the long queue.\n\nLooking for a designer and a frontend developer.",
                "Web App", arjun, 4, "In Progress", 20, "C#", "ASP.NET Core", "SQL Server", "UI/UX Design", "JavaScript");
            AddMember(canteen, riya, 15);
            AddMilestone(canteen, "Design the database", -12, 13);
            AddMilestone(canteen, "Login and register pages", -6, 7);
            AddMilestone(canteen, "Menu and order pages", 5, null);
            AddMilestone(canteen, "Testing and demo", 14, null);

            var studyBuddy = NewProject("AI Study Buddy",
                "A web app that suggests what to revise next based on a student's past quiz scores.",
                "Data / AI", priya, 3, "Open", 12, "Python", "Machine Learning", "React");
            AddMilestone(studyBuddy, "Collect quiz dataset", -3, 4);
            AddMilestone(studyBuddy, "Train the prediction model", 10, null);
            AddMilestone(studyBuddy, "Build the web interface", 20, null);

            var busTracker = NewProject("Campus Bus Tracker",
                "Live location of college buses on a map, with arrival alerts for each stop.",
                "Mobile App", karan, 4, "In Progress", 25, "Flutter", "Firebase", "Android", "Node.js");
            AddMember(busTracker, rohit, 18);
            AddMilestone(busTracker, "GPS device setup", -15, 16);
            AddMilestone(busTracker, "Live map screen", -8, 9);
            AddMilestone(busTracker, "Stop arrival alerts", -2, 2);
            AddMilestone(busTracker, "Play Store release", 12, null);

            var alumni = NewProject("Alumni Connect Portal",
                "Connects current students with alumni for mentoring, referrals and career talks.",
                "Web App", neha, 5, "Open", 5, "React", "Node.js", "SQL Server", "UI/UX Design");

            var energy = NewProject("Smart Hostel Energy Monitor",
                "Sensors track electricity use in each hostel room and show a weekly saving report.",
                "IoT", rohit, 3, "Completed", 40, "IoT", "Python", "Java");
            AddMember(energy, priya, 35);
            AddMilestone(energy, "Sensor wiring", -30, 31);
            AddMilestone(energy, "Data upload to cloud", -20, 21);
            AddMilestone(energy, "Weekly report dashboard", -10, 11);

            db.Projects.AddRange(canteen, studyBuddy, busTracker, alumni, energy);

            // ================= JOIN REQUESTS =================
            db.JoinRequests.AddRange(
                // accepted earlier (Riya is already in the canteen team)
                new JoinRequest
                {
                    Project = canteen,
                    User = riya,
                    Status = "Accepted",
                    Message = "I can design all the screens in Figma.",
                    RequestedAt = now.AddDays(-16),
                    RespondedAt = now.AddDays(-15)
                },
                // waiting for the owner
                new JoinRequest
                {
                    Project = canteen,
                    User = neha,
                    Status = "Pending",
                    Message = "I know React and JavaScript and can build the order pages.",
                    RequestedAt = now.AddHours(-5)
                },
                new JoinRequest
                {
                    Project = alumni,
                    User = riya,
                    Status = "Pending",
                    Message = "Would love to design the mentor profile pages.",
                    RequestedAt = now.AddHours(-20)
                },
                new JoinRequest
                {
                    Project = studyBuddy,
                    User = arjun,
                    Status = "Pending",
                    Message = "I can build the backend API for the model.",
                    RequestedAt = now.AddDays(-1)
                },
                // turned down
                new JoinRequest
                {
                    Project = busTracker,
                    User = arjun,
                    Status = "Rejected",
                    Message = "Interested in the backend part.",
                    RequestedAt = now.AddDays(-10),
                    RespondedAt = now.AddDays(-9)
                }
            );

            // ONE SaveChanges: all students, projects, members, milestones and requests together
            await db.SaveChangesAsync();
        }
    }
}