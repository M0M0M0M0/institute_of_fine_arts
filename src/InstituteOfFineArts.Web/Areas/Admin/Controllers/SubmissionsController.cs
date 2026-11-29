using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Audit;
using InstituteOfFineArts.Web.Infrastructure.Security;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Admin.AuditLog;
using Microsoft.AspNetCore.Mvc;

namespace InstituteOfFineArts.Web.Areas.Admin.Controllers;

/// <summary>
/// Administrator – one submission, read only (review B15, decided 29/11/2026): GET /admin/submissions/{id}. The
/// administrator may open any entry (also before the results are published) to handle complaints and corrections; the
/// opening is written to the activity log (BR-48). Grading stays with the jury, corrections go through "Published
/// results".
/// </summary>
[Route("admin/submissions")]
public class SubmissionsController : AdminBaseController
{
    /// <summary>Submission details (shared with the staff page).</summary>
    private readonly IStaffSubmissionService _submissions;

    /// <summary>The jury's score sheet.</summary>
    private readonly IEvaluationService _evaluations;

    /// <summary>The entry's history.</summary>
    private readonly IAuditLogService _audit;

    /// <summary>Receives the services through Dependency Injection.</summary>
    public SubmissionsController(IStaffSubmissionService submissions, IEvaluationService evaluations, IAuditLogService audit)
    {
        _submissions = submissions;
        _evaluations = evaluations;
        _audit = audit;
    }

    /// <summary>The entry with its result, score sheet, award, exhibitions and history.</summary>
    /// <param name="id">submission.id</param>
    /// <param name="page">History page</param>
    [HttpGet("{id:long}")]
    [AuditView]
    public async Task<IActionResult> Details(long id, [FromQuery] int page = 1)
    {
        try
        {
            var details = await _submissions.GetDetailsAsync(id);
            ViewBag.ScoreSheet = await _evaluations.GetScoreSheetAsync(id, new ScoreSheetViewer(RoleNames.Admin, User.GetProfileId()));
            ViewBag.History = new HistoryVm(
                await _audit.GetHistoryAsync(new AuditHistoryQuery { SubmissionId = id, Page = page, PageSize = 10 }),
                "History of this entry");
            return View(details);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
