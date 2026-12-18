using CampusCrew.Data;
using CampusCrew.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusCrew.Services
{
    // ===== SIGNATURE FEATURE: rule-based skill matching (no AI) =====
    // For one project:
    //   1. read the skills the project needs
    //   2. skip students already in the team
    //   3. find students who have at least one needed skill
    //   4. rank them: more matched skills first, then better skill levels
    public class SkillMatchingService
    {
        private readonly AppDbContext _db;

        public SkillMatchingService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<TeammateMatch>> FindMatchesAsync(int projectId)
        {
            // 1. Skills the project needs
            var requiredSkillIds = await _db.ProjectSkills
                .Where(ps => ps.ProjectId == projectId)
                .Select(ps => ps.SkillId)
                .ToListAsync();

            if (requiredSkillIds.Count == 0)
                return new List<TeammateMatch>();

            // 2. Students already in the team (the owner is a member too)
            var memberIds = await _db.ProjectMembers
                .Where(m => m.ProjectId == projectId)
                .Select(m => m.UserId)
                .ToListAsync();

            // 3. Students with at least one needed skill (SQL Server does this filtering)
            var matches = await _db.Users
                .AsNoTracking()
                .Where(u => !memberIds.Contains(u.UserId))
                .Where(u => u.UserSkills.Any(us => requiredSkillIds.Contains(us.SkillId)))
                .Select(u => new TeammateMatch
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    College = u.College,
                    Course = u.Course,
                    MatchedSkills = u.UserSkills
                        .Where(us => requiredSkillIds.Contains(us.SkillId))
                        .OrderBy(us => us.Skill.Name)
                        .Select(us => new MatchedSkillItem { Name = us.Skill.Name, Level = us.Level })
                        .ToList(),
                    OtherSkills = u.UserSkills
                        .Where(us => !requiredSkillIds.Contains(us.SkillId))
                        .OrderBy(us => us.Skill.Name)
                        .Select(us => us.Skill.Name)
                        .ToList()
                })
                .ToListAsync();

            // 4. Score and rank (done in C#)
            foreach (var match in matches)
                match.RequiredCount = requiredSkillIds.Count;

            return matches
                .OrderByDescending(m => m.MatchedSkills.Count)  // most needed skills first
                .ThenByDescending(m => m.LevelScore)            // then stronger skill levels
                .ThenBy(m => m.FullName)                        // then A-Z
                .ToList();
        }
    }
}