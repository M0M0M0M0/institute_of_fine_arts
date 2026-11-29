using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.Api;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Staff.ExhibitionEntries;
using InstituteOfFineArts.Web.ViewModels.Staff.Exhibitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>
/// Exhibition life cycle (review 26/11/2026, cluster 5, decided 29/11/2026): BR-43 for real events (proposals to several
/// exhibitions at once, acceptances that exclude exhibitions held at the same time, a sale that withdraws the others),
/// cancelling an exhibition before it starts, proposals still pending at the start, voiding an unpaid sale (admin),
/// "finish" in one save (C3), and the rowVersion tokens (B2).
/// </summary>
public class ExhibitionLifecycleTests : IDisposable
{
    private readonly ExhibitionEntryTestData _data = new();
    private readonly Mock<INotificationService> _notifications = new();

    private ExhibitionEntryService Entries => new(_data.Db, NullLogger<ExhibitionEntryService>.Instance, _notifications.Object);

    private ExhibitionService Exhibitions => new(_data.Db, NullLogger<ExhibitionService>.Instance, _notifications.Object);

    public void Dispose() => _data.Dispose();

    private EntryStatus StatusOf(long id) => _data.Reload(id)!.Status;

    private void VerifyWithdrawn(params long[] ids)
        => _notifications.Verify(n => n.EntriesWithdrawnAsync(It.Is<IReadOnlyCollection<long>>(x => x.OrderBy(i => i).SequenceEqual(ids.OrderBy(i => i)))), Times.Once);

    /// <summary>
    /// Accepting a proposal withdraws the painting's other pending proposals for exhibitions held at the same time, and
    /// only those; a second acceptance at the same time is then refused.
    /// </summary>
    [Fact]
    public async Task Accept_WithdrawsOverlappingProposalsOnly()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var sameTime = _data.AddExhibition("Can Tho Exhibition", 25, 40); // overlaps Upcoming (20–27) and Upcoming2 (30–35)
        var a = _data.AddEntry(s, _data.Upcoming, EntryStatus.PENDING);
        var b = _data.AddEntry(s, sameTime, EntryStatus.PENDING);
        var c = _data.AddEntry(s, _data.Upcoming2, EntryStatus.PENDING);

        await Entries.AcceptAsync(a.Id, _data.StaffId);

        Assert.Equal(EntryStatus.ACCEPTED, StatusOf(a.Id));
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(b.Id));
        Assert.Contains(_data.Upcoming.Name, _data.Reload(b.Id)!.RejectReason);
        Assert.Equal(EntryStatus.PENDING, StatusOf(c.Id));
        VerifyWithdrawn(b.Id);

        // Upcoming2 does not overlap Upcoming: it can be accepted as well
        await Entries.AcceptAsync(c.Id, _data.StaffId);
        Assert.Equal(EntryStatus.ACCEPTED, StatusOf(c.Id));
    }

    /// <summary>An acceptance at an exhibition held at the same time as an existing acceptance is refused.</summary>
    [Fact]
    public async Task Accept_AlreadyAcceptedAtTheSameTime_Refused()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var sameTime = _data.AddExhibition("Can Tho Exhibition", 25, 40);
        _data.AddEntry(s, sameTime, EntryStatus.ACCEPTED);
        // Inserted directly (an older rule or another path): the review must still refuse it
        var pending = _data.AddEntry(s, _data.Upcoming, EntryStatus.PENDING);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Entries.AcceptAsync(pending.Id, _data.StaffId));

        Assert.Equal(ExhibitionEntryRules.OverlapMessage(sameTime.Name, sameTime.StartDate, sameTime.EndDate), ex.Message);
        Assert.Equal(EntryStatus.PENDING, StatusOf(pending.Id));
    }

    /// <summary>A sale withdraws every other pending or accepted entry of the painting; it can never be sent again.</summary>
    [Fact]
    public async Task Sale_WithdrawsOtherEntries()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        var sold = _data.AddEntry(s, _data.Ongoing, EntryStatus.ACCEPTED);
        var later = _data.AddEntry(s, _data.Upcoming, EntryStatus.ACCEPTED);
        var proposal = _data.AddEntry(s, _data.Upcoming2, EntryStatus.PENDING);

        await Entries.MarkSoldAsync(sold.Id, new SoldFormVm { SoldPrice = 300m, SoldDate = ExhibitionEntryTestData.Today, CustomerId = _data.Customer.Id }, _data.StaffId);

        Assert.Equal(EntryStatus.SOLD, StatusOf(sold.Id));
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(later.Id));
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(proposal.Id));
        Assert.Equal(ExhibitionEntryRules.SoldElsewhereReason(_data.Ongoing.Name), _data.Reload(later.Id)!.RejectReason);
        VerifyWithdrawn(later.Id, proposal.Id);

        var other = _data.AddExhibition("Winter Exhibition", 60, 70);
        Assert.Empty(await _data.Db.Submissions.WhereEligible(other).ToListAsync());
    }

    /// <summary>
    /// The administrator voids an unpaid sale: back to ACCEPTED while the exhibition runs, UNSOLD once it has ended; a
    /// reason is required; a paid sale cannot be voided.
    /// </summary>
    [Fact]
    public async Task VoidSale_UnpaidOnly()
    {
        var running = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Ongoing, EntryStatus.SOLD);
        var ended = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.SOLD);
        var paid = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.SOLD, paid: true);
        Assert.Equal(2, (await Entries.GetVoidableSalesAsync()).Count);

        var noReason = await Assert.ThrowsAsync<BusinessException>(() => Entries.VoidSaleAsync(running.Id, " ", _data.StaffId));
        Assert.Equal(ExhibitionEntryService.ReasonRequiredMessage, noReason.Message);

        var changes = await Entries.VoidSaleAsync(running.Id, "Typed the wrong painting", _data.StaffId);
        await Entries.VoidSaleAsync(ended.Id, "Buyer returned it", _data.StaffId);

        var r = _data.Reload(running.Id)!;
        Assert.Equal(EntryStatus.ACCEPTED, r.Status);
        Assert.Null(r.SoldPrice);
        Assert.Null(r.CustomerId);
        Assert.Contains("Typed the wrong painting", r.Notes);
        Assert.Contains("Reason: Typed the wrong painting", changes);
        Assert.Equal(EntryStatus.UNSOLD, StatusOf(ended.Id));
        _notifications.Verify(n => n.SaleVoidedAsync(running.Id, "Typed the wrong painting"), Times.Once);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Entries.VoidSaleAsync(paid.Id, "Too late", _data.StaffId));
        Assert.Equal(ExhibitionEntryService.VoidPaidMessage, ex.Message);
        Assert.Equal(EntryStatus.SOLD, StatusOf(paid.Id));
    }

    /// <summary>
    /// Cancelling: only before the start, with a reason; pending and accepted paintings become WITHDRAWN (rejected ones
    /// stay); the exhibition becomes CANCELLED, read only, and takes no more proposals.
    /// </summary>
    [Fact]
    public async Task Cancel_BeforeStart_WithdrawsEntries()
    {
        var pending = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Upcoming, EntryStatus.PENDING);
        var accepted = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Upcoming, EntryStatus.ACCEPTED);
        var rejected = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Upcoming, EntryStatus.REJECTED);

        var noReason = await Assert.ThrowsAsync<BusinessException>(() => Exhibitions.CancelAsync(_data.Upcoming.Id, "", _data.StaffId));
        Assert.Equal(ExhibitionService.CancelReasonMessage, noReason.Message);
        var started = await Assert.ThrowsAsync<BusinessException>(() => Exhibitions.CancelAsync(_data.Ongoing.Id, "Flood", _data.StaffId));
        Assert.Equal(ExhibitionService.CancelStartedMessage, started.Message);

        await Exhibitions.CancelAsync(_data.Upcoming.Id, "The museum is closed for repairs", _data.StaffId);

        var x = await _data.Db.Exhibitions.AsNoTracking().SingleAsync(e => e.Id == _data.Upcoming.Id);
        Assert.Equal(ExhibitionStatus.CANCELLED, x.Status);
        Assert.Equal(ExhibitionStatus.CANCELLED, CompetitionStatusResolver.Resolve(x));
        Assert.Equal("The museum is closed for repairs", x.CancelReason);
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(pending.Id));
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(accepted.Id));
        Assert.Equal(EntryStatus.REJECTED, StatusOf(rejected.Id));
        Assert.Equal(ExhibitionEntryRules.CancelledReason("The museum is closed for repairs"), _data.Reload(pending.Id)!.RejectReason);
        VerifyWithdrawn(pending.Id, accepted.Id);

        // Read only, no new proposals, listed under Cancelled only
        var edit = await Exhibitions.GetForEditAsync(x.Id);
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Exhibitions.UpdateAsync(x.Id, edit));
        Assert.Equal(ExhibitionService.CancelledMessage, ex.Message);
        var propose = await Assert.ThrowsAsync<BusinessException>(() => ExhibitionEntryRules.FindUpcomingExhibitionAsync(_data.Db, x.Id));
        Assert.Equal(ExhibitionEntryRules.CancelledMessage, propose.Message);
        var cancelled = await Exhibitions.SearchAsync(new ExhibitionSearchVm { Status = ExhibitionStatus.CANCELLED });
        Assert.Equal(x.Id, Assert.Single(cancelled.Items).Id);
        var upcoming = await Exhibitions.SearchAsync(new ExhibitionSearchVm { Status = ExhibitionStatus.UPCOMING });
        Assert.DoesNotContain(upcoming.Items, i => i.Id == x.Id);
    }

    /// <summary>The status job withdraws the proposals still pending when their exhibition has started (BR-42).</summary>
    [Fact]
    public async Task StatusJob_WithdrawsPendingOfStartedExhibitions()
    {
        var ongoing = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Ongoing, EntryStatus.PENDING);
        var finished = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.PENDING);
        var upcoming = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Upcoming, EntryStatus.PENDING);

        var result = await new StatusSyncService(_data.Db, NullLogger<StatusSyncService>.Instance, _notifications.Object).SyncAsync();

        Assert.Equal(2, result.EntriesWithdrawn);
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(ongoing.Id));
        Assert.Equal(EntryStatus.WITHDRAWN, StatusOf(finished.Id));
        Assert.Equal(EntryStatus.PENDING, StatusOf(upcoming.Id));
        Assert.Equal(ExhibitionEntryRules.NotReviewedReason, _data.Reload(ongoing.Id)!.RejectReason);
        VerifyWithdrawn(ongoing.Id, finished.Id);
    }

    /// <summary>C3: "finish" turns every accepted, unsold painting of a finished exhibition into UNSOLD at once.</summary>
    [Fact]
    public async Task Finish_MarksAcceptedUnsold()
    {
        var a = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.ACCEPTED);
        var b = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.ACCEPTED);
        var sold = _data.AddEntry(_data.AddPainting(_data.Student1, Rating.BEST), _data.Finished, EntryStatus.SOLD);

        Assert.Equal(2, await Entries.FinishAsync(_data.Finished.Id, _data.StaffId));

        Assert.Equal(EntryStatus.UNSOLD, StatusOf(a.Id));
        Assert.Equal(EntryStatus.UNSOLD, StatusOf(b.Id));
        Assert.Equal(EntryStatus.SOLD, StatusOf(sold.Id));
        var ex = await Assert.ThrowsAsync<BusinessException>(() => Entries.FinishAsync(_data.Ongoing.Id, _data.StaffId));
        Assert.Equal(ExhibitionEntryService.FinishNotEndedMessage, ex.Message);
    }

    /// <summary>BR-43: new dates may not make an accepted painting hang at two exhibitions at once.</summary>
    [Fact]
    public async Task Dates_OverlappingAcceptance_Refused()
    {
        var s = _data.AddPainting(_data.Student1, Rating.BEST);
        _data.AddEntry(s, _data.Upcoming, EntryStatus.ACCEPTED);   // 20–27
        _data.AddEntry(s, _data.Upcoming2, EntryStatus.ACCEPTED);  // 30–35
        var form = await Exhibitions.GetForEditAsync(_data.Upcoming2.Id);
        form.StartDate = _data.Upcoming.EndDate; // now shares day 27

        var ex = await Assert.ThrowsAsync<BusinessException>(() => Exhibitions.UpdateAsync(_data.Upcoming2.Id, form));

        Assert.Equal(ExhibitionService.DatesOverlapMessage, ex.Message);
        form.StartDate = _data.Upcoming.EndDate.AddDays(1);
        await Exhibitions.UpdateAsync(_data.Upcoming2.Id, form);
    }

    /// <summary>B2: the rowVersion token comes from the rowversion column when there is one, and a missing token never matches.</summary>
    [Fact]
    public void RowVersion_Token()
    {
        var created = new DateTime(2026, 11, 29, 10, 0, 0);
        Assert.Equal("00000000000007D1", RowVersion.Of([0, 0, 0, 0, 0, 0, 7, 0xD1], created, null));
        Assert.True(RowVersion.Matches("00000000000007d1", [0, 0, 0, 0, 0, 0, 7, 0xD1], created, null));
        Assert.False(RowVersion.Matches("00000000000007D0", [0, 0, 0, 0, 0, 0, 7, 0xD1], created, null));
        Assert.False(RowVersion.Matches(null, [0, 0, 0, 0, 0, 0, 7, 0xD1], created, null));
        Assert.False(RowVersion.Matches(" ", null, created, null));
        Assert.True(RowVersion.Matches(RowVersion.Of(null, created, null), null, created, null));
    }
}
