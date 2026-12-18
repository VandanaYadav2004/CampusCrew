# CampusCrew

**Where Student Ideas Become Projects**

CampusCrew is a full-stack web application that helps college students turn project ideas into real teams. Students build a skill profile, post project ideas, discover teammates whose skills match what a project needs, send and manage join requests, and track team progress with milestones.

Built with **ASP.NET Core MVC**, **Entity Framework Core** and **SQL Server**.

![Home page](docs/screenshots/01-home.png)

---

## Features

| Module | What it does |
|---|---|
| **Authentication** | Register, log in and log out with cookie authentication. Passwords are stored only as salted hashes (ASP.NET Core `PasswordHasher`). |
| **Student profile** | College, course, year, bio, interests, GitHub and LinkedIn links, and technical skills with a level (Beginner / Intermediate / Advanced). |
| **Project posting** | Create and edit projects with a title, description, category, team size, required skills and status (Open / In Progress / Completed). Includes a live preview card while typing. |
| **Explore projects** | Browse all projects, search by title or description, and filter by category and skill. Public, no login needed. |
| **Skill-based team discovery** ⭐ | For a project owner, ranks students by how many of the project's required skills they have, shows a match percentage and the matching skills. |
| **Join requests** | Students request to join with a message. Owners accept or reject; accepted students are added to the team automatically. |
| **Progress tracking** | Team members add and tick milestones. Progress % is calculated from completed milestones. |
| **Student dashboard** | Personal overview: my projects, joined projects, pending requests, average progress and recent activity. |

### How skill matching works

Skill matching is **rule-based**, not AI, so every result can be explained:

1. Read the skills the project needs.
2. Skip students who are already in the team.
3. Find students who have at least one of those skills.
4. **Match %** = matched skills ÷ required skills × 100.
5. Rank by number of matched skills, then by skill level (Advanced = 3, Intermediate = 2, Beginner = 1).

The logic lives in `Services/SkillMatchingService.cs` and is registered with dependency injection.

---

## Screenshots

| Explore projects | Project details |
|---|---|
| ![Explore](docs/screenshots/02-explore.png) | ![Details](docs/screenshots/03-project-details.png) |

| Find teammates (skill matching) | Join requests |
|---|---|
| ![Find teammates](docs/screenshots/04-find-teammates.png) | ![Requests](docs/screenshots/05-requests.png) |

| Dashboard | Milestones |
|---|---|
| ![Dashboard](docs/screenshots/06-dashboard.png) | ![Milestones](docs/screenshots/07-milestones.png) |

| Student profile |
|---|
| ![Profile](docs/screenshots/08-profile.png) |

---

## Tech stack

| Layer | Technology |
|---|---|
| Language | C# |
| Framework | ASP.NET Core MVC (.NET 10) |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 10 (Code-First, migrations) |
| Frontend | Razor views, HTML5, CSS3, JavaScript, Bootstrap 5 |
| UI effects | Pure CSS and vanilla JavaScript: 3D card stack, mouse parallax, card tilt, glassmorphism, animated counters and progress bars. No 3D libraries. Respects the user's "reduce motion" setting. |
| Tools | Visual Studio 2026, SQL Server Management Studio |

---

## Database design

Nine tables, created from C# model classes with EF Core migrations:

| Table | Purpose |
|---|---|
| `Users` | Registered students (email is unique, password stored as a hash) |
| `Skills` | Available skills (seeded: C#, SQL Server, React, Python, UI/UX Design, …) |
| `UserSkills` | Which student has which skill, with a level (many-to-many) |
| `Categories` | Project categories (Web App, Mobile App, Data / AI, IoT, …) |
| `Projects` | Project ideas with owner, category, team size and status |
| `ProjectSkills` | Skills each project needs (many-to-many) |
| `JoinRequests` | Requests to join a project: Pending / Accepted / Rejected |
| `ProjectMembers` | Students in each team, including the owner (many-to-many) |
| `Milestones` | Steps of a project, used to calculate progress |

Progress %, match %, spots left and dashboard counters are **calculated, not stored**, so they never go out of sync.

---

## Security

- Passwords hashed with ASP.NET Core `PasswordHasher`; never stored as plain text.
- Cookie authentication with an HttpOnly cookie.
- `[Authorize]` on every page that needs a login.
- Ownership checked **on the server** for every edit, accept, reject and delete. Typing another project's URL does not give access.
- Anti-forgery tokens on every form (`[ValidateAntiForgeryToken]`).
- The same login error for a wrong password and an unknown email, so emails cannot be guessed.

---

## Testing

The application was tested manually against **40 test cases** (positive, negative, security and UI) covering every module. Result: **40 passed, 0 failed**.

Examples: duplicate email registration, password hashing in the database, non-owner access to the edit URL, skill-match percentages, join request rules, milestone progress, 404 handling and mobile layout.

---

## Run it locally

### Prerequisites

- Visual Studio 2026 with the **ASP.NET and web development** workload
- .NET 10 SDK
- SQL Server (Express or Developer edition) and SQL Server Management Studio

### Steps

1. Clone the repository:
   ```
   git clone https://github.com/VandanaYadav2004/CampusCrew.git
   ```
2. Open `CampusCrew.slnx` in Visual Studio.
3. In `CampusCrew/appsettings.json`, check that the connection string points to your SQL Server:
   ```json
   "DefaultConnection": "Server=localhost;Database=CampusCrewDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
   ```
4. Open **Tools → NuGet Package Manager → Package Manager Console** and run:
   ```
   Update-Database
   ```
   This creates the `CampusCrewDB` database with all tables, skills and categories.
5. Press **F5** (or the green **https** button) to run the app.

### Demo accounts

In Development mode the app adds demo students and projects on first run. All demo accounts use the password **`Demo@1234`**:

| Email | Profile |
|---|---|
| arjun@campuscrew.demo | Backend developer, owns *Smart Canteen Pre-order App* |
| riya@campuscrew.demo | UI/UX designer, member of *Smart Canteen* |
| priya@campuscrew.demo | Data science student, owns *AI Study Buddy* |
| karan@campuscrew.demo | Flutter developer, owns *Campus Bus Tracker* |
| neha@campuscrew.demo | Frontend developer, owns *Alumni Connect Portal* |
| rohit@campuscrew.demo | IoT student, owns *Smart Hostel Energy Monitor* |

---

## Project structure

```
CampusCrew/
├── docs/screenshots/          Screenshots used in this README
└── CampusCrew/
    ├── Controllers/           Account, Profile, Projects, Teammates, Requests, Milestones, Dashboard, Home
    ├── Models/                9 entity classes (one per table)
    ├── ViewModels/            Data shaped for each page and form
    ├── Data/                  AppDbContext and DbSeeder (demo data)
    ├── Services/              SkillMatchingService (signature feature)
    ├── Migrations/            EF Core migrations
    ├── Views/                 Razor pages and the shared layout
    └── wwwroot/               site.css, animations.css, site.js, Bootstrap
```

---

## Future improvements

- Owners can invite matching students directly (two-way requests)
- Profile photo upload
- Email or in-app notifications for new requests
- Task assignments inside milestones

---

## Author

**Vandana Yadav** — MCA student
GitHub: [@VandanaYadav2004](https://github.com/VandanaYadav2004)
