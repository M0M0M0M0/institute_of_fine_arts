using InstituteOfFineArts.Web.Controllers.Api.Dto;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using StudentDashboardDto = InstituteOfFineArts.Web.Controllers.Api.DashboardApiController.StudentDashboardDto;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>Home page of a student (web /student, SCR-40, and app GET /api/student/dashboard).</summary>
public class StudentDashboardService : IStudentDashboardService
{
    /// <summary>Results published within this many days are "new".</summary>
    private const int NewResultDays = 30;

    private readonly AppDbContext _db;

    /// <summary>Receives the database context through Dependency Injection.</summary>
    public StudentDashboardService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<StudentDashboardDto> GetAsync(long me)
    {
        var today = DateTimeHelper.Today;

        var studying = await _db.StudentProfiles.AnyAsync(p => p.Id == me && p.EnrollmentStatus == EnrollmentStatus.STUDYING);
        var entered = await _db.Submissions.AsNoTracking().Where(s => s.StudentId == me).Select(s => s.CompetitionId).ToListAsync();
        var rows = !studying ? [] : await _db.Competitions.AsNoTracking()
            .Where(c => c.Status != CompetitionStatus.GRADED && c.StartDate <= today && c.EndDate >= today)
            .Select(c => new { c.Id, c.Title, c.StartDate, c.EndDate, c.Status, Count = c.Submissions.Count, HasCover = c.CoverImagePath != null })
            .ToListAsync();
        var open = rows.Where(c => !entered.Contains(c.Id))
            .OrderBy(c => c.EndDate).ThenBy(c => c.Id)
            .Select(c => PublicAndSubmissionQueries.Summary(c.Id, c.Title, c.StartDate, c.EndDate, c.Status, c.Count, today, c.HasCover))
            .Where(c => c.Status == CompetitionStatus.ONGOING)
            .ToList();

        var mine = await PublicAndSubmissionQueries.MineAsync(_db, me, null, null, null, null, null);
        var editable = mine.Where(s => s.CompetitionStatus == CompetitionStatus.ONGOING).ToList();

        var since = DateTimeHelper.Now.AddDays(-NewResultDays);
        var recent = (await _db.Competitions.AsNoTracking()
            .Where(c => c.Status == CompetitionStatus.GRADED && c.PublishedAt != null && c.PublishedAt >= since)
            .Select(c => c.Id).ToListAsync()).ToHashSet();
        var newResults = mine.Where(s => s.CompetitionStatus == CompetitionStatus.GRADED && recent.Contains(s.CompetitionId)).ToList();

        var proposals = await _db.ExhibitionEntries.AsNoTracking()
            .CountAsync(e => e.Submission.StudentId == me && e.Status == EntryStatus.PENDING);
        var unpaid = await _db.ExhibitionEntries.AsNoTracking()
            .CountAsync(e => e.Submission.StudentId == me && e.Status == EntryStatus.SOLD && !e.PaidToStudent);

        return new StudentDashboardDto(open, editable, newResults, proposals, unpaid);
    }
}
