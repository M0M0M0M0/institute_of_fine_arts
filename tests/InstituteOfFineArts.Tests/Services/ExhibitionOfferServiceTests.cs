using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Exhibitions;
using InstituteOfFineArts.Web.ViewModels.Invitations;
using InstituteOfFineArts.Web.ViewModels.Staff.ExhibitionEntries;
using InstituteOfFineArts.Web.ViewModels.Student.ExhibitionEntries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// Exhibition pool (BR-55): the student's choice per painting, the staff adding pooled paintings without an invitation,
/// and paintings shown only (no asking price) that are never sold.
/// </summary>
public class ExhibitionOfferServiceTests : IDisposable
{
    private readonly ExhibitionEntryTestData _data = new();
    private readonly Mock<INotificationService> _notifications = new();

    private ExhibitionOfferService Service => new(_data.Db, _notifications.Object, NullLogger<ExhibitionOfferService>.Instance);

    private ExhibitionInvitationService Invitations => new(_data.Db, _notifications.Object, NullLogger<ExhibitionInvitationService>.Instance);

    public void Dispose() => _data.Dispose();

    private Task Offer(long submissionId, long student, ExhibitionOffer offer, decimal? price = null)
        => Service.SaveAsync(new OfferFormVm { SubmissionId = submissionId, Offer = offer, OfferPrice = price }, student);

    /// <summary>The student's choice: a price only for sale; another student's painting or a disqualified one cannot be offered.</summary>
    [Fact]
    public async Task Save_Rules()
    {
        var s = _data.AddPainting(_data.Student1, Rating.GOOD);
        var dq = _data.AddPainting(_data.Student1, Rating.DISQUALIFIED);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Offer(s.Id, _data.Student1, ExhibitionOffer.SALE));
        Assert.Equal(ExhibitionEntryRules.PriceRequiredMessage, ex.Message);
        await Assert.ThrowsAsync<NotFoundException>(() => Offer(s.Id, _data.Student2, ExhibitionOffer.DISPLAY));
        await Assert.ThrowsAsync<NotFoundException>(() => Offer(dq.Id, _data.Student1, ExhibitionOffer.DISPLAY));

        await Offer(s.Id, _data.Student1, ExhibitionOffer.SALE, 150m);
        Assert.Equal((ExhibitionOffer.SALE, (decimal?)150m), Saved(s.Id));
        await Offer(s.Id, _data.Student1, ExhibitionOffer.DISPLAY, 150m);
        Assert.Equal((ExhibitionOffer.DISPLAY, (decimal?)null), Saved(s.Id));

        var mine = await Service.GetMineAsync(_data.Student1);
        Assert.Equal([s.Id], mine.Items.Select(r => r.Id));
    }

    /// <summary>Choosing an offer is not an edit of the entry ("Last changed" stays); a new title is.</summary>
    [Fact]
    public async Task Save_DoesNotCountAsAnEditOfTheEntry()
    {
        var s = _data.AddPainting(_data.Student1, Rating.GOOD);
        var before = s.UpdatedAt;

        await Offer(s.Id, _data.Student1, ExhibitionOffer.SALE, 150m);
        Assert.Equal(before, _data.Db.Submissions.AsNoTracking().Single(x => x.Id == s.Id).UpdatedAt);

        var tracked = await _data.Db.Submissions.SingleAsync(x => x.Id == s.Id);
        tracked.Title = "New title";
        await _data.Db.SaveChangesAsync();
        Assert.NotNull(_data.Db.Submissions.AsNoTracking().Single(x => x.Id == s.Id).UpdatedAt);
    }

    private (ExhibitionOffer, decimal?) Saved(long id)
        => _data.Db.Submissions.AsNoTracking().Where(x => x.Id == id).Select(x => ValueTuple.Create(x.ExhibitionOffer, x.OfferPrice)).Single();

    /// <summary>
    /// The pool lists offered paintings only; they are no longer invited. Adding them makes ACCEPTED entries at the
    /// student's price or shown only, the student is told, and they leave the pool of that exhibition.
    /// </summary>
    [Fact]
    public async Task Pool_AddDirectly_NoInvitation()
    {
        var forSale = _data.AddPainting(_data.Student1, Rating.BEST, title: "For sale");
        var shown = _data.AddPainting(_data.Student2, Rating.MODERATE, title: "Shown");
        var notOffered = _data.AddPainting(_data.Student1, Rating.BETTER, title: "Not offered");
        await Offer(forSale.Id, _data.Student1, ExhibitionOffer.SALE, 300m);
        await Offer(shown.Id, _data.Student2, ExhibitionOffer.DISPLAY);

        var pool = await Service.GetPoolAsync(_data.Upcoming.Id);
        Assert.Equal(["For sale", "Shown"], pool.Candidates.Items.Select(c => c.Title).Order());
        Assert.Equal(["Not offered"], (await Invitations.GetCandidatesAsync(_data.Upcoming.Id, null)).Select(c => c.Title));

        Assert.Equal(2, await Service.AddAsync(_data.Upcoming.Id, [forSale.Id, shown.Id, notOffered.Id], _data.StaffId, _data.StaffAccountId));

        var entries = _data.Db.ExhibitionEntries.AsNoTracking().Where(e => e.ExhibitionId == _data.Upcoming.Id).ToList();
        Assert.All(entries, e => Assert.Equal(EntryStatus.ACCEPTED, e.Status));
        Assert.Equal(300m, entries.Single(e => e.SubmissionId == forSale.Id).AskingPrice);
        Assert.Null(entries.Single(e => e.SubmissionId == shown.Id).AskingPrice);
        _notifications.Verify(n => n.EntryAddedAsync(It.IsAny<long>()), Times.Exactly(2));
        Assert.Empty((await Service.GetPoolAsync(_data.Upcoming.Id)).Candidates.Items);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Service.AddAsync(_data.Upcoming.Id, [notOffered.Id], _data.StaffId, _data.StaffAccountId));
        Assert.Equal(ExhibitionOfferService.NoneAddedMessage, ex.Message);
    }

    /// <summary>A painting shown only is never sold nor turned UNSOLD, by the staff or by the end of the exhibition.</summary>
    [Fact]
    public async Task ShownOnly_NeverSold()
    {
        var s = _data.AddPainting(_data.Student1, Rating.GOOD);
        var entry = _data.AddEntry(s, _data.Ongoing, EntryStatus.ACCEPTED);
        entry.AskingPrice = null;
        _data.Db.SaveChanges();
        var entries = new ExhibitionEntryService(_data.Db, NullLogger<ExhibitionEntryService>.Instance, _notifications.Object);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => entries.MarkSoldAsync(entry.Id,
            new SoldFormVm { SoldPrice = 100m, SoldDate = ExhibitionEntryTestData.Today, CustomerId = _data.Customer.Id }, _data.StaffId));
        Assert.Equal(ExhibitionEntryService.NotForSaleMessage, ex.Message);
        Assert.False((await entries.GetDetailsAsync(entry.Id)).CanSell);
    }

    /// <summary>The student may lend a painting for display only when proposing it or agreeing to an invitation.</summary>
    [Fact]
    public async Task ProposeAndAccept_NotForSale()
    {
        var a = _data.AddPainting(_data.Student1, Rating.BEST);
        var students = new StudentExhibitionEntryService(_data.Db, NullLogger<StudentExhibitionEntryService>.Instance);
        var id = await students.CreateAsync(new ProposeEntryFormVm { ExhibitionId = _data.Upcoming.Id, SubmissionId = a.Id, NotForSale = true },
            _data.Student1, _data.Student1Account);
        Assert.Null(_data.Db.ExhibitionEntries.AsNoTracking().Single(e => e.Id == id).AskingPrice);

        var b = _data.AddPainting(_data.Student1, Rating.BETTER);
        await Invitations.InviteAsync(new InviteFormVm
        {
            ExhibitionId = _data.Upcoming.Id, SubmissionIds = [b.Id], RespondBy = ExhibitionEntryTestData.Today.AddDays(3),
        }, _data.StaffId);
        var invitation = _data.Db.ExhibitionInvitations.AsNoTracking().Single();
        var entryId = await Invitations.AcceptAsync(invitation.Id, null, _data.Student1, _data.Student1Account, notForSale: true);
        Assert.Null(_data.Db.ExhibitionEntries.AsNoTracking().Single(e => e.Id == entryId).AskingPrice);
    }
}
