using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>Fills the fixed dates of the timeline (BR-29) that a test does not care about.</summary>
internal static class CompetitionFormExtensions
{
    /// <summary>Announced tomorrow (a competition that has started: on its start date), graded from the day after the deadline to tomorrow at the earliest, results the day after.</summary>
    /// <param name="form">Form</param>
    /// <param name="announced">Announcement to use (an older competition keeps the day it was created), or null</param>
    public static CompetitionFormVm WithSchedule(this CompetitionFormVm form, DateOnly? announced = null)
    {
        var today = DateTimeHelper.Today;
        if (form.StartDate is { } start && form.EndDate is { } end)
        {
            form.AnnouncedDate ??= announced ?? (start <= today ? start : today.AddDays(1));
            form.GradingStartDate ??= end.AddDays(1);
            var last = form.GradingStartDate.Value;
            form.GradingEndDate ??= last < today.AddDays(1) ? today.AddDays(1) : last;
            form.ResultsDate ??= form.GradingEndDate.Value.AddDays(1);
        }
        return form;
    }
}
