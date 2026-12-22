using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.Services.Interfaces;
using InstituteOfFineArts.Web.ViewModels.Common;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Competition management for staff. The stored status column is refreshed on every save; screens always show
/// the status calculated from the dates (CompetitionStatusResolver), so they are right even before the
/// nightly status job (BE2-05) runs.
/// </summary>
public partial class CompetitionService : ICompetitionService
{
    /// <summary>Message when a competition with entries is deleted (TC-M05-06).</summary>
    public const string HasSubmissionsDeleteMessage = "A competition with submissions cannot be deleted.";

    /// <summary>Message when a GRADED competition is edited.</summary>
    public const string GradedReadOnlyMessage = "Results have been published; this competition can no longer be edited.";

    /// <summary>Message when the start date changes after entries exist.</summary>
    public const string StartLockedMessage = "The start date cannot be changed after students have submitted entries.";

    /// <summary>Message when the end date is moved earlier after entries exist.</summary>
    public const string EndOnlyExtendMessage = "Entries already exist, so the end date can only be extended.";

    /// <summary>Message when the end date is extended after grading has started (BA-01: the entry could otherwise be
    /// replaced after it was evaluated, so the evaluation would describe another picture).</summary>
    public const string ExtendAfterGradingMessage = "Grading has already started, so the end date can no longer be extended.";

    /// <summary>Message when the title changes after entries exist.</summary>
    public const string TitleLockedMessage = "The title cannot be changed after students have submitted entries.";

    /// <summary>Advice shown until at least one award exists (BR-09).</summary>
    public const string NoAwardsWarning = "No awards yet. Add at least one award before the competition starts.";

    /// <summary>Warning on the details page: nobody can grade without a jury.</summary>
    public const string NoJuryWarning = "This competition has no jury yet: choose the teachers who will grade it on the edit page.";

    /// <summary>Warning on the details page: grading needs criteria.</summary>
    public const string NoCriteriaWarning = "This competition has no grading criteria yet: choose them and their weights on the edit page.";

    /// <summary>Database access.</summary>
    private readonly AppDbContext _db;

    /// <summary>Codes tried for a new competition before giving up.</summary>
    private const int MaxCodeAttempts = 10;

    /// <summary>Stores cover images.</summary>
    private readonly IFileStorageService _files;

    /// <summary>Logs created / changed / deleted competitions.</summary>
    private readonly ILogger<CompetitionService> _logger;

    /// <summary>Tells the students about a new competition (optional feature M12).</summary>
    private readonly INotificationService _notifications;

    /// <summary>Receives the required services through Dependency Injection.</summary>
    public CompetitionService(AppDbContext db, IFileStorageService files, ILogger<CompetitionService> logger,
        INotificationService notifications)
    {
        _db = db;
        _files = files;
        _logger = logger;
        _notifications = notifications;
    }

    /// <inheritdoc />
    public async Task<PagedResult<CompetitionListItemVm>> SearchAsync(CompetitionSearchVm search, int pageSize = 10, long? judgeId = null)
    {
        var now = DateTimeHelper.Now;
        var query = _db.Competitions.AsNoTracking().AsQueryable();

        // A teacher sees a competition that is not announced yet only when they are on its jury (BR-29)
        if (judgeId is { } judge)
        {
            query = query.Where(c => c.Judges.Any(j => j.JudgeId == judge)
                                     || !c.Milestones.Any(m => m.Type == MilestoneType.ANNOUNCED && m.Date > now));
        }

        // Keyword: part of the title or the code
        if (!string.IsNullOrWhiteSpace(search.Keyword))
        {
            var keyword = search.Keyword.Trim();
            query = query.Where(c => c.Title.Contains(keyword) || c.Code.Contains(keyword));
        }

        // Status: the same rule as CompetitionStatusResolver, written as a query so SQL Server filters it
        query = query.WhereStatus(search.Status, now);

        // Date range: competitions whose period overlaps [From, To]
        if (search.From is { } from)
        {
            var first = DateTimeHelper.StartOfDay(from);
            query = query.Where(c => c.EndDate >= first);
        }
        if (search.To is { } to)
        {
            var after = DateTimeHelper.StartOfNextDay(to);
            query = query.Where(c => c.StartDate < after);
        }

        var ordered = search.Sort switch
        {
            CompetitionSort.Oldest => query.OrderBy(c => c.StartDate).ThenBy(c => c.Id),
            CompetitionSort.Deadline => query.OrderBy(c => c.EndDate).ThenBy(c => c.Id),
            CompetitionSort.Title => query.OrderBy(c => c.Title).ThenBy(c => c.Id),
            CompetitionSort.Entries => query.OrderByDescending(c => c.Submissions.Count).ThenByDescending(c => c.Id),
            _ => query.OrderByDescending(c => c.StartDate).ThenByDescending(c => c.Id),
        };
        var rows = ordered
            .Select(c => new CompetitionListItemVm
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                Status = c.Status,
                SubmissionCount = c.Submissions.Count,
                AwardCount = c.Awards.Count,
                HasCover = c.CoverImagePath != null,
            });

        var page = await PagedResult<CompetitionListItemVm>.CreateAsync(rows, search.Page, pageSize);

        // Show the status for today, not the possibly stale stored value
        foreach (var item in page.Items)
        {
            item.Status = CompetitionStatusResolver.Resolve(
                new Competition { Status = item.Status, StartDate = item.StartDate, EndDate = item.EndDate }, now);
        }
        return page;
    }

    /// <inheritdoc />
    public async Task<CompetitionDetailsVm> GetDetailsAsync(long id, long? judgeId = null)
    {
        var schedule = await CompetitionSchedule.LoadAsync(_db, id);
        if (judgeId is { } judge && schedule.IsHidden(DateTimeHelper.Now)
            && !await _db.CompetitionJudges.AnyAsync(j => j.CompetitionId == id && j.JudgeId == judge))
        {
            throw new NotFoundException($"Competition {id} was not found.");
        }
        var c = await _db.Competitions
            .AsNoTracking()
            .Include(x => x.CreatedByStaff).ThenInclude(s => s.Account)
            .Include(x => x.PublishedByStaff).ThenInclude(s => s!.Account)
            .Include(x => x.Awards).ThenInclude(a => a.IssuedAwards)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException($"Competition {id} was not found.");
        var submissionCount = await _db.Submissions.CountAsync(s => s.CompetitionId == id);
        var evaluatedCount = await _db.Submissions.CountAsync(s => s.CompetitionId == id && s.Evaluation != null);
        var status = CompetitionStatusResolver.Resolve(c);

        // Winners of each award (task BE1-11): student and artwork, grouped by award below
        var winners = await _db.AwardsIssued.AsNoTracking()
            .Where(i => i.CompetitionAward.CompetitionId == id)
            .OrderBy(i => i.IssuedDate).ThenBy(i => i.Id)
            .Select(i => new
            {
                i.CompetitionAwardId,
                Vm = new AwardWinnerVm(i.Id, i.SubmissionId, i.Submission.Title, i.Submission.Student.Account.FullName,
                    i.Submission.Student.StudentCode, i.IssuedDate),
            })
            .ToListAsync();

        var vm = new CompetitionDetailsVm
        {
            Id = c.Id,
            Code = c.Code,
            Title = c.Title,
            Description = c.Description,
            Rules = c.Rules,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            Status = status,
            HasCover = c.CoverImagePath != null,
            CreatedByName = c.CreatedByStaff?.Account?.FullName ?? string.Empty,
            CreatedAt = c.CreatedAt,
            PublishedAt = c.PublishedAt,
            PublishedByName = c.PublishedByStaff?.Account?.FullName,
            ResultRemarks = c.ResultRemarks,
            AutoPublish = c.AutoPublish,
            SubmissionCount = submissionCount,
            EvaluatedCount = evaluatedCount,
            Awards = c.Awards.OrderBy(a => a.Rank).ThenBy(a => a.AwardName)
                .Select(a => new AwardRowVm(a.Id, a.AwardName, a.Rank, a.PrizeValue, a.Quantity, a.PrizeDescription, a.IssuedAwards.Count)
                {
                    Winners = winners.Where(w => w.CompetitionAwardId == a.Id).Select(w => w.Vm).ToList(),
                })
                .ToList(),
            CanEdit = status != CompetitionStatus.GRADED,
            CanManageAwards = status != CompetitionStatus.GRADED,
            CanDelete = submissionCount == 0,
            // Task BE1-11: awards are issued when CLOSED or GRADED (BR-32); results are published from CLOSED (BR-08)
            CanPublish = status == CompetitionStatus.CLOSED,
            PublishBlockedReason = submissionCount > evaluatedCount
                ? CompetitionResultService.NotGradedMessage(submissionCount - evaluatedCount)
                : null,
        };
        // Winners come from the jury's scores when the results are published: nobody issues an award by hand

        // Jury (with how many entries each judge graded) and criteria
        vm.Jury = await _db.CompetitionJudges.AsNoTracking().Where(j => j.CompetitionId == id)
            .OrderByDescending(j => j.IsChair).ThenBy(j => j.Judge.Account.FullName)
            .Select(j => new JudgeRowVm(j.Judge.Account.FullName, j.IsChair,
                _db.JudgeEvaluations.Count(e => e.JudgeId == j.JudgeId && e.Submission.CompetitionId == id)))
            .ToListAsync();
        vm.Criteria = await _db.CompetitionCriteria.AsNoTracking().Where(c => c.CompetitionId == id)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .Select(c => new CriterionRowVm(c.Criterion.Name, c.Criterion.Description, c.WeightPercent))
            .ToListAsync();
        vm.Schedule = schedule;
        if (status != CompetitionStatus.GRADED && vm.Jury.Count == 0)
        {
            vm.Warnings.Add(NoJuryWarning);
        }
        if (status != CompetitionStatus.GRADED && vm.Criteria.Count == 0)
        {
            vm.Warnings.Add(NoCriteriaWarning);
        }
        if (status == CompetitionStatus.CLOSED && vm.Jury.Count == 0)
        {
            vm.PublishBlockedReason = CompetitionResultService.NoJuryMessage;
        }

        // BR-09: awards must exist before the competition opens
        if (vm.Awards.Count == 0 && status is CompetitionStatus.UPCOMING or CompetitionStatus.ONGOING)
        {
            vm.Warnings.Add(NoAwardsWarning);
        }
        return vm;
    }

    /// <inheritdoc />
    public async Task<CompetitionFormVm> GetForEditAsync(long id)
    {
        var c = await FindAsync(id);
        EnsureEditable(c);
        var form = new CompetitionFormVm
        {
            Id = c.Id,
            Code = c.Code,
            Title = c.Title,
            // For the editor: older plain text becomes paragraphs, so its line breaks are not lost
            Description = RichText.ToHtml(c.Description),
            Rules = RichText.ToHtml(c.Rules),
            HasCover = c.CoverImagePath != null,
            HasSubmissions = await _db.Submissions.AnyAsync(s => s.CompetitionId == id),
            Awards = await AwardRowsAsync(id),
            Milestones = await MilestoneRowsAsync(id),
            AutoPublish = c.AutoPublish,
        };
        await FillFixedDatesAsync(form, c);
        await LoadJuryAndCriteriaAsync(form);
        await FillJuryOptionsAsync(form);
        return form;
    }

    /// <inheritdoc />
    public Task<List<CompetitionAwardRowVm>> AwardRowsAsync(long competitionId)
        => _db.CompetitionAwards.AsNoTracking()
            .Where(a => a.CompetitionId == competitionId)
            .OrderBy(a => a.Rank).ThenBy(a => a.Id)
            .Select(a => new CompetitionAwardRowVm
            {
                Id = a.Id, AwardName = a.AwardName, Rank = a.Rank, PrizeValue = a.PrizeValue, Quantity = a.Quantity,
                PrizeDescription = a.PrizeDescription, IssuedCount = a.IssuedAwards.Count,
            })
            .ToListAsync();

    /// <inheritdoc />
    public async Task<long> CreateAsync(CompetitionFormVm form, long staffProfileId)
    {
        try
        {
            return await CreateCoreAsync(form, staffProfileId);
        }
        catch
        {
            _restoreTimes?.Invoke();
            throw;
        }
    }

    /// <summary>Puts back the times typed on the form after <see cref="PinTodayToNow"/>, when the save fails.</summary>
    private Action? _restoreTimes;

    private async Task<long> CreateCoreAsync(CompetitionFormVm form, long staffProfileId)
    {
        _restoreTimes = PinTodayToNow(form, null, null, null);
        EnsureCloseNotPassed(form, null);
        var (start, end) = Dates(form);

        // BR-06, BR-29: every date of a new competition is now or later
        EnsureNotTooSoon(form, start, end, before: null, own: null);

        // Awards typed on the same form: checked before anything is saved, then inserted with the competition
        var awards = CheckAwardRows(form.Awards, otherNames: []);

        var competition = new Competition
        {
            Code = await NextCodeAsync(start),
            Title = form.Title.Trim(),
            Description = CleanRich(form.Description, nameof(CompetitionFormVm.Description), "Description"),
            Rules = CleanRich(form.Rules, nameof(CompetitionFormVm.Rules), "Rules & conditions"),
            StartDate = start,
            EndDate = end,
            CreatedBy = staffProfileId,
            AutoPublish = form.AutoPublish,
        };
        competition.Status = CompetitionStatusResolver.Resolve(competition);
        // Timeline milestones typed on the same form (BR-29)
        AddMilestones(competition, form);
        // Jury and criteria typed on the same form, checked and inserted with the competition
        await AddJuryAndCriteriaAsync(competition, form);
        foreach (var a in awards)
        {
            competition.Awards.Add(new CompetitionAward
            {
                AwardName = a.Name, Rank = a.Rank, PrizeValue = a.Prize, Quantity = a.Quantity, PrizeDescription = a.Description,
            });
        }
        _db.Competitions.Add(competition);
        await InsertAsync(competition);

        // Cover after the insert: the file goes in the folder of the new id.
        // A rejected or failed cover undoes the insert, so the user can correct the form and save again.
        if (form.CoverImage is { Length: > 0 })
        {
            try
            {
                competition.CoverImagePath = await _files.SaveCompetitionCoverAsync(form.CoverImage, competition.Id,
                    nameof(CompetitionFormVm.CoverImage));
                await SaveOrDeleteFileAsync(competition.CoverImagePath);
            }
            catch
            {
                _db.Competitions.Remove(competition);
                await _db.SaveChangesAsync();
                throw;
            }
        }

        _logger.LogInformation("Competition {Code} created by staff {StaffId}", competition.Code, staffProfileId);

        // M12: every active student hears about the new competition (in-app + e-mail; never fails the save), unless it is
        // announced later: then the schedule job tells them at that moment (BR-29)
        if (!CompetitionSchedule.Of(competition.Milestones).IsHidden(DateTimeHelper.Now))
        {
            await _notifications.CompetitionCreatedAsync(competition.Id);
        }
        return competition.Id;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> UpdateAsync(long id, CompetitionFormVm form)
    {
        try
        {
            return await UpdateCoreAsync(id, form);
        }
        catch
        {
            _restoreTimes?.Invoke();
            throw;
        }
    }

    private async Task<IReadOnlyList<string>> UpdateCoreAsync(long id, CompetitionFormVm form)
    {
        // The competition's row is locked like publishing does (BR-08): a save of the jury or the criteria cannot land
        // just after the results were published, and a publish waits for this save
        await using var transaction = await CompetitionWriteLock.BeginAsync(_db, id);
        var c = await FindAsync(id);
        EnsureEditable(c);
        var current = await CurrentDatesAsync(c);
        var ownDates = await _db.CompetitionMilestones.AsNoTracking().Where(m => m.CompetitionId == id && m.Type == MilestoneType.OTHER)
            .ToDictionaryAsync(m => m.Id, m => m.Date);
        _restoreTimes = PinTodayToNow(form, current, c.StartDate, ownDates);
        EnsureCloseNotPassed(form, c.EndDate);
        var (start, end) = Dates(form);
        var hasSubmissions = await _db.Submissions.AnyAsync(s => s.CompetitionId == id);

        if (hasSubmissions)
        {
            // BR-10: entries exist → title and start date are fixed, the end date can only move later
            if (form.Title.Trim() != c.Title)
            {
                throw new BusinessException(TitleLockedMessage, nameof(CompetitionFormVm.Title));
            }
            if (start != c.StartDate)
            {
                throw new BusinessException(StartLockedMessage, nameof(CompetitionFormVm.StartDate));
            }
            if (end < c.EndDate)
            {
                throw new BusinessException(EndOnlyExtendMessage, nameof(CompetitionFormVm.EndDate));
            }
            // BA-01: extending reopens the competition (ONGOING) and lets students replace their pictures, so it is only
            // allowed before the first grade of any judge (judge_evaluation; the result row only exists once the whole
            // jury has graded); afterwards a grade could describe a picture that was replaced. Results made before
            // juries existed (evaluation without judge rows) count too.
            if (end > c.EndDate
                && (await _db.JudgeEvaluations.AnyAsync(e => e.Submission.CompetitionId == id)
                    || await _db.Evaluations.AnyAsync(e => e.Submission.CompetitionId == id)))
            {
                throw new BusinessException(ExtendAfterGradingMessage, nameof(CompetitionFormVm.EndDate));
            }
        }
        // BR-29: a date that changes is now or later
        EnsureNotTooSoon(form, start, end, (c, current), ownDates);

        // What changed, for the competition's history (audit log): "End date: 20 Nov 2026 → 25 Nov 2026"
        var changes = new List<string>();
        void Changed(string field, string? before, string? after)
        {
            if (before != after)
            {
                changes.Add($"{field}: {Short(before)} → {Short(after)}");
            }
        }
        Changed("Title", c.Title, form.Title.Trim());
        Changed("Start date", CompetitionTime.Start(c.StartDate), CompetitionTime.Start(start));
        Changed("End date", CompetitionTime.End(c.EndDate), CompetitionTime.End(end));
        Changed("Publish automatically", c.AutoPublish ? "yes" : "no", form.AutoPublish ? "yes" : "no");
        var description = CleanRich(form.Description, nameof(CompetitionFormVm.Description), "Description");
        var rules = CleanRich(form.Rules, nameof(CompetitionFormVm.Rules), "Rules & conditions");
        if (!RichText.SameContent(c.Description, description)) changes.Add("Description changed");
        if (!RichText.SameContent(c.Rules, rules)) changes.Add("Rules changed");

        c.Title = form.Title.Trim();
        c.Description = description;
        c.Rules = rules;
        c.StartDate = start;
        c.EndDate = end;
        c.AutoPublish = form.AutoPublish;
        c.Status = CompetitionStatusResolver.Resolve(c);

        // Awards of the form (added, changed, removed): checked first, saved in the same SaveChanges as the competition
        changes.AddRange(await SyncAwardsAsync(c.Id, form.Awards));

        // Timeline milestones (BR-29)
        changes.AddRange(await SyncMilestonesAsync(c.Id, form, start, end));

        // Jury and criteria (criteria locked once grading started)
        var juryChanges = await SyncJuryAndCriteriaAsync(c.Id, form);
        changes.AddRange(juryChanges);

        // Cover: a new file replaces the old one; "remove" clears it. Old files are deleted only after saving.
        var oldCover = c.CoverImagePath;
        string? newCover = null;
        if (form.CoverImage is { Length: > 0 })
        {
            newCover = await _files.SaveCompetitionCoverAsync(form.CoverImage, c.Id, nameof(CompetitionFormVm.CoverImage));
            c.CoverImagePath = newCover;
        }
        else if (form.RemoveCover)
        {
            c.CoverImagePath = null;
        }

        if (newCover != null) changes.Add(oldCover == null ? "Cover image added" : "Cover image replaced");
        else if (oldCover != null && c.CoverImagePath == null) changes.Add("Cover image removed");

        try
        {
            await _db.SaveChangesAsync();
            // A jury change while grading changes which entries are complete: recalculate their results
            if (juryChanges.Count > 0 && CompetitionStatusResolver.Resolve(c) == CompetitionStatus.CLOSED)
            {
                await JuryResults.RecomputeAsync(_db, c.Id);
            }
            await CompetitionWriteLock.CommitAsync(transaction);
        }
        catch
        {
            // Nothing was kept (the transaction rolls back): the new cover file must not stay behind either
            _files.Delete(newCover);
            throw;
        }
        if (oldCover != null && oldCover != c.CoverImagePath)
        {
            _files.Delete(oldCover);
        }
        _logger.LogInformation("Competition {Code} updated", c.Code);
        return changes;
    }

    /// <summary>Value in the change list: "–" when empty, cut to 60 characters.</summary>
    private static string Short(string? value)
        => string.IsNullOrWhiteSpace(value) ? "–" : value.Length <= 60 ? value : value[..57] + "…";

    /// <inheritdoc />
    public async Task DeleteAsync(long id)
    {
        var c = await FindAsync(id);

        // BR-11: only without entries (their images and evaluations must never be lost)
        if (await _db.Submissions.AnyAsync(s => s.CompetitionId == id))
        {
            throw new BusinessException(HasSubmissionsDeleteMessage);
        }

        // Awards are removed by the cascade rule; notifications that open this competition would lead nowhere, so they go
        // with it in the same save (bell, list and app); the cover file after the delete succeeded
        var links = NotificationService.CompetitionLinks(id);
        _db.Notifications.RemoveRange(await _db.Notifications.Where(n => links.Contains(n.Link)).ToListAsync());
        _db.Competitions.Remove(c);
        await _db.SaveChangesAsync();
        _files.Delete(c.CoverImagePath);
        _logger.LogInformation("Competition {Code} deleted", c.Code);
    }

    /// <summary>
    /// Next code for the start year: CT{year}-{nn}, nn = highest existing number + 1 (CT2026-01, CT2026-02…).
    /// </summary>
    private async Task<string> NextCodeAsync(DateTime start)
    {
        var prefix = $"CT{start.Year}-";
        var codes = await _db.Competitions.Where(c => c.Code.StartsWith(prefix)).Select(c => c.Code).ToListAsync();
        var max = codes.Select(code => int.TryParse(code[prefix.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"{prefix}{max + 1:D2}";
    }

    /// <summary>
    /// Saves a new competition. When another one took its code in the meantime (unique index), it gets the next code and is
    /// saved again.
    /// </summary>
    private async Task InsertAsync(Competition competition)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException) when (attempt < MaxCodeAttempts)
            {
                if (!await _db.Competitions.AsNoTracking().AnyAsync(c => c.Code == competition.Code))
                {
                    throw;
                }
                competition.Code = await NextCodeAsync(competition.StartDate);
            }
        }
    }

    /// <summary>Saves pending changes; when that fails, deletes the file just written so it is not orphaned.</summary>
    private async Task SaveOrDeleteFileAsync(string? newFile)
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            _files.Delete(newFile);
            throw;
        }
    }

    /// <summary>Loads a tracked competition or throws NotFoundException.</summary>
    private async Task<Competition> FindAsync(long id)
        => await _db.Competitions.FirstOrDefaultAsync(c => c.Id == id)
           ?? throw new NotFoundException($"Competition {id} was not found.");

    /// <summary>GRADED competitions are read only (BR-10).</summary>
    private static void EnsureEditable(Competition c)
    {
        if (c.Status == CompetitionStatus.GRADED)
        {
            throw new BusinessException(GradedReadOnlyMessage);
        }
    }

    /// <summary>Both dates from a validated form; checked again here so no caller can skip BR-06.</summary>
    private static (DateTime Start, DateTime End) Dates(CompetitionFormVm form)
    {
        if (form.Opens is not { } start || form.Closes is not { } end)
        {
            throw new BusinessException("Please choose the start and end dates.", nameof(CompetitionFormVm.StartDate));
        }
        if (end <= start)
        {
            throw new BusinessException(CompetitionFormVm.EndBeforeStartMessage, nameof(CompetitionFormVm.EndDate));
        }
        return (start, end);
    }

    /// <summary>Trims text; blank becomes null.</summary>
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Description / Rules from the rich text editor (BR-50): sanitized HTML, null when there is no text; at most
    /// <see cref="RichText.MaxTextLength"/> characters of text and <see cref="RichText.MaxHtmlLength"/> of HTML.
    /// </summary>
    private static string? CleanRich(string? posted, string field, string label)
    {
        var html = RichText.Clean(posted, allowImages: true);
        if (RichText.ToPlainText(html).Length > RichText.MaxTextLength)
        {
            throw new BusinessException($"{label} must be at most {RichText.MaxTextLength} characters of text.", field);
        }
        if (html?.Length > RichText.MaxHtmlLength)
        {
            throw new BusinessException($"{label} has too much formatting. Remove some of it or shorten the text.", field);
        }
        return html;
    }

    /// <summary>A valid award row: position in the form (for the error key), id (0 = new) and the cleaned values.</summary>
    private sealed record AwardRow(int Index, long Id, string Name, int Rank, decimal Prize, int Quantity, string? Description);

    /// <summary>Error key of one field of an award row, e.g. "Awards[2].PrizeValue" (shown next to that cell).</summary>
    private static string AwardField(int index, string? field) => $"{nameof(CompetitionFormVm.Awards)}[{index}].{field ?? nameof(CompetitionAwardRowVm.AwardName)}";

    /// <summary>
    /// Checks the award rows that are kept (not removed, not blank) with the rules of the award form and makes their
    /// names unique, also against <paramref name="otherNames"/> (awards of the competition not on the form).
    /// </summary>
    private static List<AwardRow> CheckAwardRows(IReadOnlyList<CompetitionAwardRowVm> rows, IEnumerable<string> otherNames)
    {
        var result = new List<AwardRow>();
        var names = new HashSet<string>(otherNames, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Remove || row.IsBlank) continue;
            (string Name, int Rank, decimal Prize, int Quantity) v;
            try
            {
                v = CompetitionAwardService.Validate(row.AwardName, row.Rank, row.PrizeValue, row.Quantity, row.PrizeDescription);
            }
            catch (BusinessException ex)
            {
                throw new BusinessException(ex.Message, AwardField(i, ex.Field));
            }
            if (!names.Add(v.Name))
            {
                throw new BusinessException(CompetitionAwardService.DuplicateNameMessage, AwardField(i, nameof(CompetitionAwardRowVm.AwardName)));
            }
            result.Add(new AwardRow(i, row.Id, v.Name, v.Rank, v.Prize, v.Quantity, Clean(row.PrizeDescription)));
        }
        return result;
    }

    /// <summary>
    /// Applies the award rows of the edit form to the competition (saved by the caller's SaveChanges, so together with
    /// the competition): new rows are added, rows of existing awards update them, removed rows delete them.
    /// Awards that are not on the form at all are left as they are. An award already given cannot be removed and its
    /// quantity cannot go below the number given (BR-31), like on the award form.
    /// </summary>
    /// <returns>The changes for the history: "Award added: Third Prize ($100)", "Award removed: …", "Award changed: …"</returns>
    private async Task<List<string>> SyncAwardsAsync(long competitionId, List<CompetitionAwardRowVm> rows)
    {
        var changes = new List<string>();
        var existing = await _db.CompetitionAwards.Where(a => a.CompetitionId == competitionId).ToListAsync();
        var issued = await _db.AwardsIssued.Where(i => i.CompetitionAward.CompetitionId == competitionId)
            .GroupBy(i => i.CompetitionAwardId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var posted = rows.Where(r => r.Id != 0).Select(r => r.Id).ToHashSet();

        // Rows of awards of another competition (tampered form) are refused
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id != 0 && existing.All(a => a.Id != rows[i].Id))
            {
                throw new BusinessException("This award does not belong to the competition. Reload the page and try again.", AwardField(i, null));
            }
        }

        var kept = CheckAwardRows(rows, otherNames: existing.Where(a => !posted.Contains(a.Id)).Select(a => a.AwardName));

        // Removed rows
        for (var i = 0; i < rows.Count; i++)
        {
            if (!rows[i].Remove || rows[i].Id == 0) continue;
            var award = existing.Single(a => a.Id == rows[i].Id);
            if (issued.GetValueOrDefault(award.Id) > 0)
            {
                throw new BusinessException(CompetitionAwardService.IssuedDeleteMessage, AwardField(i, null));
            }
            _db.CompetitionAwards.Remove(award);
            changes.Add($"Award removed: {award.AwardName}");
        }

        // Changed and new rows
        foreach (var row in kept)
        {
            if (row.Id == 0)
            {
                _db.CompetitionAwards.Add(new CompetitionAward
                {
                    CompetitionId = competitionId, AwardName = row.Name, Rank = row.Rank, PrizeValue = row.Prize,
                    Quantity = row.Quantity, PrizeDescription = row.Description,
                });
                changes.Add($"Award added: {row.Name} (rank {row.Rank}, {row.Prize:$#,##0.##} × {row.Quantity})");
                continue;
            }
            var award = existing.Single(a => a.Id == row.Id);
            var given = issued.GetValueOrDefault(award.Id);
            if (row.Quantity < given)
            {
                throw new BusinessException(
                    $"This award has already been given {given} time(s), so the quantity cannot be less than {given}.",
                    AwardField(row.Index, nameof(CompetitionAwardRowVm.Quantity)));
            }
            var before = $"{award.AwardName}, rank {award.Rank}, {award.PrizeValue:$#,##0.##} × {award.Quantity}";
            var after = $"{row.Name}, rank {row.Rank}, {row.Prize:$#,##0.##} × {row.Quantity}";
            if (before != after || award.PrizeDescription != row.Description)
            {
                changes.Add(before == after ? $"Award changed: {row.Name} (description)" : $"Award changed: {before} → {after}");
            }
            award.AwardName = row.Name;
            award.Rank = row.Rank;
            award.PrizeValue = row.Prize;
            award.Quantity = row.Quantity;
            award.PrizeDescription = row.Description;
        }
        return changes;
    }
}
