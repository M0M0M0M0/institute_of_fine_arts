using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>ExhibitionInvitationService (BR-51): who can be invited, answering, withdrawing, expired and impossible invitations.</summary>
public class ExhibitionInvitationServiceTests : IDisposable
{
    private readonly ExhibitionEntryTestData _data = new();
    private static readonly DateOnly Today = ExhibitionEntryTestData.Today;
    private readonly Mock<INotificationService> _notifications = new();

    private ExhibitionInvitationService Service => new(_data.Db, _notifications.Object, NullLogger<ExhibitionInvitationService>.Instance);

    public void Dispose() => _data.Dispose();

    private InviteFormVm Form(params long[] submissions)
        => new() { ExhibitionId = _data.Upcoming.Id, SubmissionIds = submissions.ToList(), Message = "  Please come  ", RespondBy = Today.AddDays(5) };

    private async Task<long> InviteAsync(Submission s)
    {
        await Service.InviteAsync(Form(s.Id), _data.StaffId);
        return _data.Db.ExhibitionInvitations.OrderByDescending(i => i.Id).First().Id;
    }

    private ExhibitionInvitation Reload(long id) => _data.Db.ExhibitionInvitations.AsNoTracking().Single(i => i.Id == id);

    [Fact]
    public async Task Candidates_OnlyPossiblePaintings()
    {
        var best = _data.AddPainting(_data.Student1, Rating.BEST, title: "Best");
        var better = _data.AddPainting(_data.Student2, Rating.BETTER, title: "Better");
        _data.AddPainting(_data.Student1, Rating.DISQUALIFIED, title: "Disqualified");
        _data.AddPainting(_data.Student1, Rating.BEST, _data.Closed, "Not published");
        var sold = _data.AddPainting(_data.Student1, Rating.BEST, title: "Sold");
        _data.AddEntry(sold, _data.Finished, EntryStatus.SOLD);
        var sent = _data.AddPainting(_data.Student1, Rating.BEST, title: "Sent");
        _data.AddEntry(sent, _data.Upcoming, EntryStatus.REJECTED);

        Assert.Equal(["Best", "Better"], (await Service.GetCandidatesAsync(_data.Upcoming.Id, null)).Select(c => c.Title));
        Assert.Equal(["Better"], (await Service.GetCandidatesAsync(_data.Upcoming.Id, "Binh")).Select(c => c.Title));

        // Invited or refused: not again
        var id = await InviteAsync(best);
        Assert.Equal(["Better"], (await Service.GetCandidatesAsync(_data.Upcoming.Id, null)).Select(c => c.Title));
        await Service.DeclineAsync(id, null, _data.Student1);
        Assert.Equal(["Better"], (await Service.GetCandidatesAsync(_data.Upcoming.Id, null)).Select(c => c.Title));
        Assert.Equal(2, (await Service.GetCandidatesAsync(_data.Upcoming2.Id, "Be")).Count(c => c.Id == best.Id || c.Id == better.Id));
    }

    /// <summary>
    /// Invitation form: filters by painting, student (name or code) and competition; highest jury score first, the score
    /// shown with 2 decimals; 20 paintings a page.
    /// </summary>
    [Fact]
    public async Task Form_FiltersScoreOrderAndPages()
    {
        var low = _data.AddPainting(_data.Student1, Rating.BEST, title: "Morning Mist");
        var high = _data.AddPainting(_data.Student2, Rating.BETTER, title: "River Song");
        _data.Db.Evaluations.Single(e => e.SubmissionId == low.Id).TotalScore = 85.125m;
        _data.Db.Evaluations.Single(e => e.SubmissionId == high.Id).TotalScore = 91.5m;
        _data.Db.SaveChanges();

        var all = await Service.GetNewFormAsync(_data.Upcoming.Id);
        Assert.Equal(["River Song", "Morning Mist"], all.Candidates.Items.Select(c => c.Title));
        Assert.Equal(85.13m, all.Candidates.Items[1].Score);
        Assert.Equal([(_data.Graded.Id, _data.Graded.Title)], all.Competitions.Select(c => (c.Id, c.Title)));

        Task<IEnumerable<string>> Titles(InvitationCandidateFilter f) => Service.GetNewFormAsync(_data.Upcoming.Id, f)
            .ContinueWith(t => t.Result.Candidates.Items.Select(c => c.Title));
        Assert.Equal(["Morning Mist"], await Titles(new InvitationCandidateFilter(Painting: "Mist")));
        Assert.Equal(["River Song"], await Titles(new InvitationCandidateFilter(Student: "HV0002")));
        Assert.Equal(["River Song"], await Titles(new InvitationCandidateFilter(Student: "Binh")));
        Assert.Empty(await Titles(new InvitationCandidateFilter(CompetitionId: -1)));
        Assert.Equal(2, (await Titles(new InvitationCandidateFilter(CompetitionId: _data.Graded.Id))).Count());

        for (var i = 0; i < ExhibitionInvitationService.PageSize; i++)
        {
            _data.AddPainting(_data.Student1, Rating.BEST, title: $"Extra {i:00}");
        }
        var page2 = await Service.GetNewFormAsync(_data.Upcoming.Id, page: 2);
        Assert.Equal((2, 2, 22), (page2.Candidates.Page, page2.Candidates.TotalPages, page2.Candidates.TotalCount));
        Assert.Equal(2, page2.Candidates.Items.Count);
    }

    [Fact]
    public async Task Invite_SavesAndTells_LeavesOutImpossible()
    {
        var a = _data.AddPainting(_data.Student1, Rating.BEST);
        var b = _data.AddPainting(_data.Student2, Rating.BETTER);
        var good = _data.AddPainting(_data.Student2, Rating.DISQUALIFIED);

        Assert.Equal(2, await Service.InviteAsync(Form(a.Id, b.Id, b.Id, good.Id), _data.StaffId));

        var rows = _data.Db.ExhibitionInvitations.AsNoTracking().ToList();
        Assert.Equal([a.Id, b.Id], rows.Select(r => r.SubmissionId).Order());
        Assert.All(rows, r => Assert.Equal(("Please come", InvitationStatus.PENDING, _data.StaffId), (r.Message, r.Status, r.InvitedBy)));
        _notifications.Verify(n => n.InvitedAsync(It.Is<IReadOnlyCollection<long>>(i => i.Count == 2)), Times.Once);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.InviteAsync(Form(a.Id), _data.StaffId));
        Assert.Equal(ExhibitionInvitationService.NoneInvitedMessage, ex.Message);
    }

    [Fact]
    public async Task Invite_Invalid_Refused()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        async Task<string> FailAsync(Action<InviteFormVm> change)
        {
            var form = Form(s.Id);
            change(form);
            return (await Assert.ThrowsAsync<BusinessException>(() => Service.InviteAsync(form, _data.StaffId))).Message;
        }
        Assert.Equal(InviteFormVm.SelectMessage, await FailAsync(f => f.SubmissionIds = []));
        Assert.Equal(ExhibitionInvitationService.RespondByMessage, await FailAsync(f => f.RespondBy = null));
        Assert.Equal(ExhibitionInvitationService.RespondByMessage, await FailAsync(f => f.RespondBy = Today.AddDays(-1)));
        Assert.Equal(ExhibitionInvitationService.RespondByMessage, await FailAsync(f => f.RespondBy = _data.Upcoming.StartDate));
        Assert.Equal(ExhibitionInvitationService.MessageTooLongMessage, await FailAsync(f => f.Message = new string('x', 501)));
        Assert.Equal(ExhibitionEntryRules.NotUpcomingMessage, await FailAsync(f => f.ExhibitionId = _data.Ongoing.Id));
        Assert.Empty(_data.Db.ExhibitionInvitations);
    }

    [Fact]
    public async Task Accept_MakesAnAcceptedEntry_WithTheStudentsPrice()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var id = await InviteAsync(s);
        // Own proposal for an exhibition at the same time: withdrawn (BR-43)
        _data.Upcoming2.StartDate = _data.Upcoming.EndDate;
        var pending = _data.AddEntry(s, _data.Upcoming2, EntryStatus.PENDING);

        var entryId = await Service.AcceptAsync(id, 250.50m, _data.Student1, _data.Student1Account);

        var e = _data.Reload(entryId)!;
        Assert.Equal((EntryStatus.ACCEPTED, 250.50m, _data.Upcoming.Id, _data.Student1Account, (long?)_data.StaffId),
            (e.Status, e.AskingPrice, e.ExhibitionId, e.ProposedBy, e.ReviewedBy));
        Assert.Equal(EntryStatus.WITHDRAWN, _data.Reload(pending.Id)!.Status);
        var i = Reload(id);
        Assert.Equal((InvitationStatus.ACCEPTED, (long?)entryId), (i.Status, i.EntryId));
        Assert.NotNull(i.RespondedAt);
        _notifications.Verify(n => n.InvitationAnsweredAsync(id), Times.Once);
        Assert.Equal((InvitationState.ACCEPTED, (decimal?)250.50m), ((await Service.GetMineAsync(id, _data.Student1)).State, (await Service.GetMineAsync(id, _data.Student1)).AskingPrice));
        // Only once
        Assert.Equal(ExhibitionInvitationService.NotOpenMessage,
            (await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, 1m, _data.Student1, _data.Student1Account))).Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(1.234)]
    public async Task Accept_BadPrice_Refused(double? price)
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, (decimal?)price, _data.Student1, _data.Student1Account));
        Assert.Equal("AskingPrice", ex.Field);
        Assert.Equal(InvitationStatus.PENDING, Reload(id).Status);
        Assert.Empty(_data.Db.ExhibitionEntries);
    }

    [Fact]
    public async Task OtherStudent_NotFound()
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.GetMineAsync(id, _data.Student2));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.AcceptAsync(id, 10m, _data.Student2, 99));
        await Assert.ThrowsAsync<NotFoundException>(() => Service.DeclineAsync(id, null, _data.Student2));
        Assert.Empty(await Service.GetMineAsync(_data.Student2));
    }

    [Fact]
    public async Task Decline_KeepsTheReason()
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        await Service.DeclineAsync(id, " At home ", _data.Student1);
        Assert.Equal((InvitationStatus.DECLINED, "At home"), (Reload(id).Status, Reload(id).DeclineReason));
        _notifications.Verify(n => n.InvitationAnsweredAsync(id), Times.Once);
        await Assert.ThrowsAsync<BusinessException>(() => Service.WithdrawAsync(id));
    }

    [Fact]
    public async Task Withdraw_TellsTheStudent()
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        Assert.Equal(_data.Upcoming.Id, await Service.WithdrawAsync(id));
        Assert.Equal(InvitationState.WITHDRAWN, Assert.Single(await Service.GetForExhibitionAsync(_data.Upcoming.Id)).State);
        _notifications.Verify(n => n.InvitationsWithdrawnAsync(It.Is<IReadOnlyCollection<long>>(i => i.Single() == id)), Times.Once);
        await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, 10m, _data.Student1, _data.Student1Account));
    }

    /// <summary>The last day has passed: expired; the painting can be invited again.</summary>
    [Fact]
    public async Task Expired_CannotAnswer_CanBeInvitedAgain()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var id = await InviteAsync(s);
        _data.Db.ExhibitionInvitations.Single().RespondBy = Today.AddDays(-1);
        _data.Db.SaveChanges();

        Assert.Equal(InvitationState.EXPIRED, (await Service.GetMineAsync(id, _data.Student1)).State);
        Assert.Equal(ExhibitionInvitationService.ExpiredMessage,
            (await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, 10m, _data.Student1, _data.Student1Account))).Message);
        Assert.Equal(1, await Service.InviteAsync(Form(s.Id), _data.StaffId));
        Assert.Equal(InvitationStatus.EXPIRED, Reload(id).Status);
    }

    /// <summary>Sold, sent there or accepted elsewhere at the same time: no longer possible.</summary>
    [Fact]
    public async Task Impossible_CannotBeAccepted()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var id = await InviteAsync(s);
        _data.Upcoming2.StartDate = _data.Upcoming.EndDate;
        _data.AddEntry(s, _data.Upcoming2, EntryStatus.ACCEPTED);

        Assert.Equal(InvitationState.UNAVAILABLE, (await Service.GetMineAsync(id, _data.Student1)).State);
        await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, 10m, _data.Student1, _data.Student1Account));
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.DeclineAsync(id, null, _data.Student1));
        Assert.Equal(ExhibitionInvitationService.UnavailableMessage, ex.Message);
        Assert.Equal(InvitationStatus.PENDING, Reload(id).Status);
    }

    /// <summary>BR-51: once the exhibition has started (dates moved earlier) the invitation cannot be answered any more.</summary>
    [Fact]
    public async Task ExhibitionStarted_CannotBeAnswered()
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        _data.Upcoming.StartDate = DateTimeHelper.Today;
        _data.Db.SaveChanges();

        await Assert.ThrowsAsync<BusinessException>(() => Service.AcceptAsync(id, 10m, _data.Student1, _data.Student1Account));
        await Assert.ThrowsAsync<BusinessException>(() => Service.DeclineAsync(id, null, _data.Student1));
        Assert.Equal(InvitationStatus.PENDING, Reload(id).Status);
    }

    /// <summary>Deleting an exhibition without entries removes its invitations; the waiting students are told.</summary>
    [Fact]
    public async Task DeletedExhibition_TellsWaitingStudents()
    {
        await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        var exhibitions = new ExhibitionService(_data.Db, NullLogger<ExhibitionService>.Instance, _notifications.Object);

        await exhibitions.DeleteAsync(_data.Upcoming.Id);

        Assert.Empty(_data.Db.ExhibitionInvitations);
        _notifications.Verify(n => n.NotifyAsync(It.Is<IEnumerable<long>>(a => a.Single() == _data.Student1Account),
            ExhibitionService.InvitationDeletedTitle, It.IsAny<string>(), "/student/exhibitions", false, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Cancelling the exhibition closes its open invitations and tells the students.</summary>
    [Fact]
    public async Task CancelledExhibition_ClosesInvitations()
    {
        var id = await InviteAsync(_data.AddPainting(_data.Student1, Rating.BEST));
        var exhibitions = new ExhibitionService(_data.Db, NullLogger<ExhibitionService>.Instance, _notifications.Object);
        await exhibitions.CancelAsync(_data.Upcoming.Id, "Rain", _data.StaffId);
        Assert.Equal(InvitationStatus.WITHDRAWN, Reload(id).Status);
        _notifications.Verify(n => n.InvitationsWithdrawnAsync(It.Is<IReadOnlyCollection<long>>(i => i.Single() == id)), Times.Once);
    }
}
