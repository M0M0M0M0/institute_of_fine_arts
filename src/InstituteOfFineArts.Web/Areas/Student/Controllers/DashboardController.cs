using InstituteOfFineArts.Web.Controllers.Api;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Student.Controllers;

/// <summary>
/// Home page of the Student area (/student, SCR-40): competitions open for entries with their deadlines, the student's
/// entries that can still be edited, results published in the last 30 days, and what waits in exhibitions. Same data
/// as the home screen of the app (GET /api/student/dashboard).
/// </summary>
public class DashboardController : StudentBaseController
{
    private readonly AppDbContext _db;

    /// <summary>Receives the database context through Dependency Injection.</summary>
    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Shows the home page of the area.</summary>
    public async Task<IActionResult> Index()
        => View(await DashboardApiController.StudentDashboardAsync(_db, User.GetProfileId()));
}
