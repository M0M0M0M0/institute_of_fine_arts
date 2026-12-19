using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Demo;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Admin.Demo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Areas.Admin.Controllers;

/// <summary>
/// Administrator – clock of the demo mode (<see cref="DemoClock"/>): GET /admin/demo-clock shows the demo date and what
/// the next day brings, POST next-day moves one day forward, POST reset returns to the real time. Outside the demo mode
/// the page does not exist (404).
/// </summary>
[Route("admin/demo-clock")]
public class DemoClockController : AdminBaseController
{
    private readonly DemoClock _clock;
    private readonly AppDbContext _db;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public DemoClockController(DemoClock clock, AppDbContext db)
    {
        _clock = clock;
        _db = db;
    }

    /// <summary>The demo date and the events of the next day.</summary>
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (!_clock.Enabled) return NotFound();
        var today = DateTimeHelper.Today;
        var tomorrow = today.AddDays(1);
        var events = new List<DemoEventVm>();
        var open = _db.Competitions.AsNoTracking().Where(c => c.Status != CompetitionStatus.GRADED);
        events.AddRange(await open.Where(c => c.Milestones.Any(m => m.Type == MilestoneType.ANNOUNCED && m.Date == tomorrow))
            .Select(c => new DemoEventVm(c.Title, "is announced: students and visitors see it for the first time")).ToListAsync());
        events.AddRange(await open.Where(c => c.StartDate == tomorrow).Select(c => new DemoEventVm(c.Title, "opens for entries")).ToListAsync());
        events.AddRange(await open.Where(c => c.EndDate == today).Select(c => new DemoEventVm(c.Title, "closes: no more entries, the jury can grade")).ToListAsync());
        events.AddRange(await open.Where(c => c.Milestones.Any(m => m.Type == MilestoneType.RESULTS && m.Date == tomorrow))
            .Select(c => new DemoEventVm(c.Title, "publishes its results automatically when every entry is graded")).ToListAsync());
        events.AddRange(await _db.Exhibitions.AsNoTracking().Where(e => e.Status != ExhibitionStatus.CANCELLED && e.StartDate == tomorrow)
            .Select(e => new DemoEventVm(e.Name, "starts")).ToListAsync());
        events.AddRange(await _db.Exhibitions.AsNoTracking().Where(e => e.Status != ExhibitionStatus.CANCELLED && e.EndDate == today)
            .Select(e => new DemoEventVm(e.Name, "ends")).ToListAsync());
        return View(new DemoClockVm(today, _clock.DaysAhead, events));
    }

    /// <summary>One day forward.</summary>
    [HttpPost("next-day")]
    public async Task<IActionResult> NextDay()
    {
        if (!_clock.Enabled) return NotFound();
        await _clock.NextDayAsync();
        TempData["Success"] = $"It is now {DateTimeHelper.Today:dddd, dd MMM yyyy} on this site.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Back to the real time.</summary>
    [HttpPost("reset")]
    public IActionResult Reset()
    {
        if (!_clock.Enabled) return NotFound();
        _clock.Reset();
        TempData["Success"] = "Back to the real time.";
        return RedirectToAction(nameof(Index));
    }
}
