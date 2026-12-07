using StudentDashboardDto = InstituteOfFineArts.Web.Controllers.Api.DashboardApiController.StudentDashboardDto;

namespace InstituteOfFineArts.Web.Services.Interfaces;

/// <summary>Home page of a student, the same on the web (/student, SCR-40) and in the app.</summary>
public interface IStudentDashboardService
{
    /// <summary>
    /// ONGOING competitions the student has not entered (none when the student is not STUDYING – suspended, dropped or
    /// graduated students cannot enter), own entries that can still be edited, results published in the last 30 days,
    /// pending exhibition proposals and sold paintings not paid yet.
    /// </summary>
    /// <param name="studentProfileId">student_profile.id</param>
    Task<StudentDashboardDto> GetAsync(long studentProfileId);
}
