using InstituteOfFineArts.Web.Controllers;
using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Security.Claims;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// Notifications whose page is gone: deleting a competition removes its notifications, and opening one that is left (older
/// rows, a withdrawn exhibition entry) marks it as read and goes to the list with a message instead of a 404.
/// </summary>
public class NotificationTargetTests : IDisposable
{
    private readonly ExhibitionEntryTestData _data = new();

    private AppDbContext Db => _data.Db;

    private NotificationService Service => new(Db, NullLogger<NotificationService>.Instance);

    private Account Student => Db.StudentProfiles.Where(s => s.Id == _data.Student1).Select(s => s.Account).Single();

    public void Dispose() => _data.Dispose();

    private Competition AddCompetition(int announcedIn = 0)
    {
        var c = new Competition
        {
            Code = "N" + Guid.NewGuid().ToString("N")[..8], Title = "To delete", CreatedBy = Db.StaffProfiles.First().Id,
            StartDate = DateTimeHelper.Today.AddDays(5).Opens(), EndDate = DateTimeHelper.Today.AddDays(9).Closes(),
        };
        c.Milestones.Add(new CompetitionMilestone { Type = MilestoneType.ANNOUNCED, Date = DateTimeHelper.Today.AddDays(announcedIn).Opens(), Title = "Competition announced" });
        Db.Competitions.Add(c);
        Db.SaveChanges();
        return c;
    }

    private Notification Notify(string? link)
    {
        var n = new Notification { AccountId = Student.Id, Title = "T", Message = "M", Link = link };
        Db.Notifications.Add(n);
        Db.SaveChanges();
        return n;
    }

    /// <summary>The three links of the competition go with it; another id that starts with the same digits and other links stay.</summary>
    [Fact]
    public async Task DeleteCompetition_RemovesItsNotifications()
    {
        var c = AddCompetition();
        foreach (var link in NotificationService.CompetitionLinks(c.Id))
        {
            Notify(link);
        }
        Notify(NotificationService.CompetitionLink(c.Id) + "0");
        Notify(NotificationService.ResultsLink);
        Notify(null);

        await new CompetitionService(Db, new Mock<IFileStorageService>().Object, NullLogger<CompetitionService>.Instance, Service).DeleteAsync(c.Id);

        Assert.Equal([NotificationService.CompetitionLink(c.Id) + "0", NotificationService.ResultsLink, null], Db.Notifications.OrderBy(n => n.Id).Select(n => n.Link));
    }

    /// <summary>Existing pages and lists open; deleted, hidden and other people's do not.</summary>
    [Fact]
    public async Task UnavailableReason()
    {
        var me = Student.Id;
        var c = AddCompetition();
        var hidden = AddCompetition(announcedIn: 2);
        Assert.Null(await Service.UnavailableReasonAsync(null, me));
        Assert.Null(await Service.UnavailableReasonAsync(NotificationService.ResultsLink, me));
        Assert.Null(await Service.UnavailableReasonAsync("/student/exhibition-entries", me));
        Assert.Null(await Service.UnavailableReasonAsync(NotificationService.CompetitionLink(c.Id), me));
        Assert.Equal(NotificationService.CompetitionGoneMessage, await Service.UnavailableReasonAsync(NotificationService.CompetitionLink(hidden.Id), me));
        Assert.Equal(NotificationService.CompetitionGoneMessage, await Service.UnavailableReasonAsync(NotificationService.CompetitionLink(99999), me));
        Assert.Equal(NotificationService.EntryGoneMessage, await Service.UnavailableReasonAsync(NotificationService.EntryLink(99999), me));
        // Another role now
        Assert.Equal(NotificationService.PageGoneMessage, await Service.UnavailableReasonAsync(NotificationService.StaffCompetitionLink(c.Id), me));

        // The jury's page: only its members
        var judge = new StaffProfile
        {
            StaffCode = "NV0099", JoinedDate = new DateOnly(2024, 1, 1),
            Account = new Account { Username = "teacher99", FullName = "T", Email = "t99@ifa.local", Role = Role.TEACHER, PasswordHash = "x" },
        };
        Db.StaffProfiles.Add(judge);
        Db.SaveChanges();
        Assert.Equal(NotificationService.CompetitionGoneMessage, await Service.UnavailableReasonAsync(NotificationService.JuryCompetitionLink(c.Id), judge.AccountId));
        Db.CompetitionJudges.Add(new CompetitionJudge { CompetitionId = c.Id, JudgeId = judge.Id });
        Db.SaveChanges();
        Assert.Null(await Service.UnavailableReasonAsync(NotificationService.JuryCompetitionLink(c.Id), judge.AccountId));
    }

    /// <summary>Opening: an old notification of a deleted competition is read and the list says why; a living one opens.</summary>
    [Fact]
    public async Task Open_DeletedPage_BackToTheList()
    {
        var c = AddCompetition();
        var alive = Notify(NotificationService.CompetitionLink(c.Id));
        var dead = Notify(NotificationService.CompetitionLink(99999));
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Student.Id.ToString())], "test")) };
        var url = new Mock<IUrlHelper>();
        url.Setup(u => u.IsLocalUrl(It.IsAny<string>())).Returns(true);
        var controller = new NotificationsController(Service)
        {
            ControllerContext = new ControllerContext { HttpContext = http }, Url = url.Object,
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>()),
        };

        Assert.Equal(alive.Link, Assert.IsType<LocalRedirectResult>(await controller.Read(alive.Id)).Url);
        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(await controller.Read(dead.Id)).ActionName);
        Assert.Equal(NotificationService.CompetitionGoneMessage, controller.TempData["Error"]);
        Assert.All(Db.Notifications, n => Assert.True(n.IsRead));

        // The notification itself is gone (removed with its competition while the bell was open)
        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(await controller.Read(123456)).ActionName);
        Assert.Equal(NotificationsController.NotificationGoneMessage, controller.TempData["Error"]);
    }
}
