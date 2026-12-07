using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Student.Controllers;

/// <summary>
/// Home page of the Student area (/student, SCR-40): competitions open for entries with their deadlines, the student's
/// entries that can still be edited, results published in the last 30 days, and what waits in exhibitions. Same data
/// as the home screen of the app (GET /api/student/dashboard).
/// </summary>
public class DashboardController : StudentBaseController
{
    private readonly IStudentDashboardService _dashboard;

    /// <summary>Receives the service through Dependency Injection.</summary>
    public DashboardController(IStudentDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    /// <summary>Shows the home page of the area.</summary>
    public async Task<IActionResult> Index() => View(await _dashboard.GetAsync(User.GetProfileId()));
}
