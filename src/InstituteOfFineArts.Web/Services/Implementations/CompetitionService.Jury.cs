using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Staff.Competitions;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.Web.Services.Implementations;

/// <summary>
/// Jury and grading criteria entered on the competition create / edit form (review 11/2026).
/// <list type="bullet">
/// <item>Jury: active TEACHER accounts. A jury has exactly one chair, who is one of them: a single member is the chair, two
/// or more need the chair to be chosen, and a chair who is not on the jury is refused. Members already on the jury
/// stay valid even when their account was locked meanwhile, so the form can still be saved. Adding a judge while
/// grading makes the entries incomplete again until the new judge grades them.</item>
/// <item>A judge can be removed at any time before publishing, also after grading (they left, were locked…). Their
/// grades are kept in the database but no longer count or show anywhere (only the current jury's grades make the
/// result, JuryResults); putting the same judge back on the jury brings their grades back, no regrading.</item>
/// <item>Criteria: chosen from the library with a weight each; no criterion twice; each weight &gt; 0 with at most 2
/// decimals; the weights add up to exactly 100. Locked as soon as one entry has been graded (scores would be wrong).</item>
/// <item>Both may be left empty while the competition is being prepared; grading needs them and publishing needs a
/// complete jury grading (CompetitionResultService).</item>
/// </list>
/// </summary>
public partial class CompetitionService
{
    /// <summary>Weights do not add up to 100.</summary>
    public const string WeightsTotalMessage = "The weights of the criteria must add up to exactly 100 %.";

    /// <summary>A weight is missing or out of range.</summary>
    public const string WeightRangeMessage = "Each weight must be more than 0 and at most 100, with at most 2 decimals.";

    /// <summary>A weight is empty and the other weights leave nothing to share (CriterionWeights).</summary>
    public const string NoWeightLeftMessage = "Please enter a weight for this criterion, or lower the others so that some of the 100 % is left for it.";

    /// <summary>A criterion was chosen twice.</summary>
    public const string CriterionTwiceMessage = "This criterion is already on the list.";

    /// <summary>Criteria cannot change once grading started.</summary>
    public const string CriteriaLockedMessage = "Entries have already been graded, so the criteria and their weights can no longer change.";

    /// <summary>A chosen judge is not an active teacher.</summary>
    public const string NotTeacherMessage = "Only active teacher accounts can be on the jury.";

    /// <summary>The chosen chair is not one of the judges.</summary>
    public const string ChairNotOnJuryMessage = "The chair must be on the jury.";

    /// <summary>Two or more judges and no chair chosen.</summary>
    public const string ChairRequiredMessage = "Please choose the chair of the jury.";

    /// <inheritdoc />
    public async Task FillJuryOptionsAsync(CompetitionFormVm form)
    {
        var graded = form.Id == 0 ? [] : await _db.JudgeEvaluations.AsNoTracking()
            .Where(e => e.Submission.CompetitionId == form.Id).Select(e => e.JudgeId).Distinct().ToListAsync();
        form.JudgeOptions = await _db.StaffProfiles.AsNoTracking()
            // Active teachers, plus whoever is on the jury now (even locked) so they can be seen and removed
            .Where(s => (s.Account.Role == Role.TEACHER && s.Account.Active) || form.JudgeIds.Contains(s.Id))
            .OrderBy(s => s.Account.FullName)
            .Select(s => new JudgeOptionVm(s.Id, s.Account.FullName, s.SubjectsInCharge, graded.Contains(s.Id)))
            .ToListAsync();
        var used = form.Criteria.Select(c => c.CriterionId).ToList();
        form.CriterionOptions = await _db.GradingCriteria.AsNoTracking()
            .Where(c => c.Active || used.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new CriterionOptionVm(c.Id, c.Name, c.Description, c.Active))
            .ToListAsync();
        form.CriteriaLocked = graded.Count > 0;
    }

    /// <summary>Puts the current jury and criteria of a competition on the edit form.</summary>
    private async Task LoadJuryAndCriteriaAsync(CompetitionFormVm form)
    {
        var jury = await _db.CompetitionJudges.AsNoTracking().Where(j => j.CompetitionId == form.Id).ToListAsync();
        form.JudgeIds = jury.Select(j => j.JudgeId).ToList();
        form.ChairId = jury.FirstOrDefault(j => j.IsChair)?.JudgeId;
        form.Criteria = await _db.CompetitionCriteria.AsNoTracking().Where(c => c.CompetitionId == form.Id)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Id)
            .Select(c => new CompetitionCriterionRowVm { CriterionId = c.CriterionId, Weight = c.WeightPercent })
            .ToListAsync();
    }

    /// <summary>
    /// Checks the jury of the form; returns the judges and the chair (null when nobody is chosen). New members must be
    /// active teachers; members already on the jury (<paramref name="current"/>) are accepted as they are, otherwise a
    /// judge locked meanwhile would make the whole form impossible to save (review A2).
    /// </summary>
    private async Task<(List<long> Judges, long? Chair)> CheckJuryAsync(CompetitionFormVm form, IReadOnlyCollection<long> current)
    {
        var judges = form.JudgeIds.Where(id => id > 0).Distinct().ToList();
        var added = judges.Where(id => !current.Contains(id)).ToList();
        if (added.Count > 0)
        {
            var teachers = await _db.StaffProfiles.CountAsync(s => added.Contains(s.Id) && s.Account.Role == Role.TEACHER && s.Account.Active);
            if (teachers != added.Count)
            {
                throw new BusinessException(NotTeacherMessage, nameof(CompetitionFormVm.JudgeIds));
            }
        }
        // BR-25: the chair is one of the members, never silently replaced or dropped; a single member is the chair
        if (form.ChairId is { } chosen && !judges.Contains(chosen))
        {
            throw new BusinessException(ChairNotOnJuryMessage, nameof(CompetitionFormVm.ChairId));
        }
        // Two or more judges: the chair must be chosen (also for an older jury saved without one)
        if (form.ChairId == null && judges.Count > 1)
        {
            throw new BusinessException(ChairRequiredMessage, nameof(CompetitionFormVm.ChairId));
        }
        return (judges, form.ChairId ?? (judges.Count == 1 ? judges[0] : null));
    }

    /// <summary>Checks the criteria rows of the form (blank rows skipped); returns (criterion, weight) in form order.</summary>
    private async Task<List<(long CriterionId, decimal Weight)>> CheckCriteriaAsync(CompetitionFormVm form, IReadOnlyCollection<long> alreadyUsed)
    {
        var rows = new List<(long, decimal)>();
        var seen = new HashSet<long>();
        for (var i = 0; i < form.Criteria.Count; i++)
        {
            var row = form.Criteria[i];
            if (row.CriterionId == 0 && row.Weight == null)
            {
                continue;
            }
            var field = $"{nameof(CompetitionFormVm.Criteria)}[{i}]";
            if (row.CriterionId == 0)
            {
                throw new BusinessException("Please choose a criterion.", field + "." + nameof(CompetitionCriterionRowVm.CriterionId));
            }
            if (!seen.Add(row.CriterionId))
            {
                throw new BusinessException(CriterionTwiceMessage, field + "." + nameof(CompetitionCriterionRowVm.CriterionId));
            }
            if (row.Weight == null)
            {
                throw new BusinessException(NoWeightLeftMessage, field + "." + nameof(CompetitionCriterionRowVm.Weight));
            }
            if (row.Weight is not { } weight || weight <= 0 || weight > 100 || decimal.Round(weight, 2) != weight)
            {
                throw new BusinessException(WeightRangeMessage, field + "." + nameof(CompetitionCriterionRowVm.Weight));
            }
            rows.Add((row.CriterionId, weight));
        }
        if (rows.Count > 0)
        {
            var ids = rows.Select(r => r.Item1).ToList();
            var valid = await _db.GradingCriteria.CountAsync(c => ids.Contains(c.Id) && (c.Active || alreadyUsed.Contains(c.Id)));
            if (valid != ids.Count)
            {
                throw new BusinessException("A chosen criterion is no longer available. Reload the page and try again.", nameof(CompetitionFormVm.Criteria));
            }
            if (rows.Sum(r => r.Item2) != 100m)
            {
                throw new BusinessException(WeightsTotalMessage, nameof(CompetitionFormVm.Criteria));
            }
        }
        return rows;
    }

    /// <summary>Adds the jury and criteria of a new competition (saved with it).</summary>
    private async Task AddJuryAndCriteriaAsync(Competition competition, CompetitionFormVm form)
    {
        var (judges, chair) = await CheckJuryAsync(form, []);
        var criteria = await CheckCriteriaAsync(form, []);
        foreach (var judge in judges)
        {
            competition.Judges.Add(new CompetitionJudge { JudgeId = judge, IsChair = judge == chair });
        }
        for (var i = 0; i < criteria.Count; i++)
        {
            competition.Criteria.Add(new CompetitionCriterion { CriterionId = criteria[i].CriterionId, WeightPercent = criteria[i].Weight, SortOrder = i });
        }
    }

    /// <summary>
    /// Brings the jury and criteria of an existing competition in line with the form (not saved yet).
    /// Returns the changes for the competition's history.
    /// </summary>
    private async Task<List<string>> SyncJuryAndCriteriaAsync(long competitionId, CompetitionFormVm form)
    {
        var changes = new List<string>();
        var graded = await _db.JudgeEvaluations.Where(e => e.Submission.CompetitionId == competitionId)
            .Select(e => e.JudgeId).Distinct().ToListAsync();
        // Projected first: ToDictionaryAsync runs its selectors in memory, where Account is not loaded
        var names = await _db.StaffProfiles.Where(s => s.Account.Role == Role.TEACHER)
            .Select(s => new { s.Id, s.Account.FullName })
            .ToDictionaryAsync(s => s.Id, s => s.FullName);

        // ---- jury
        var current = await _db.CompetitionJudges.Where(j => j.CompetitionId == competitionId).ToListAsync();
        var (judges, chair) = await CheckJuryAsync(form, current.Select(m => m.JudgeId).ToList());
        foreach (var member in current.Where(m => !judges.Contains(m.JudgeId)))
        {
            // Their grades (judge_evaluation) stay in the database, hidden and not counted (JuryResults only reads the
            // current jury); the results are recalculated after the save
            _db.CompetitionJudges.Remove(member);
            var name = names.GetValueOrDefault(member.JudgeId, "#" + member.JudgeId);
            changes.Add(graded.Contains(member.JudgeId)
                ? $"Judge removed: {name} (their grades are kept but no longer count)"
                : $"Judge removed: {name}");
        }
        foreach (var judge in judges)
        {
            var member = current.FirstOrDefault(m => m.JudgeId == judge);
            if (member == null)
            {
                _db.CompetitionJudges.Add(new CompetitionJudge { CompetitionId = competitionId, JudgeId = judge, IsChair = judge == chair });
                var name = names.GetValueOrDefault(judge, "#" + judge);
                changes.Add(graded.Contains(judge)
                    ? $"Judge added again: {name} (their earlier grades count again)"
                    : $"Judge added: {name}");
            }
            else if (member.IsChair != (judge == chair))
            {
                member.IsChair = judge == chair;
                if (member.IsChair) changes.Add($"Chair of the jury: {names.GetValueOrDefault(judge, "#" + judge)}");
            }
        }

        // ---- criteria (locked once grading started: the posted rows are ignored)
        var existing = await _db.CompetitionCriteria.Include(c => c.Criterion).Where(c => c.CompetitionId == competitionId)
            .OrderBy(c => c.SortOrder).ToListAsync();
        if (graded.Count > 0)
        {
            var posted = form.Criteria.Where(r => r.CriterionId != 0 || r.Weight != null).Select(r => (r.CriterionId, r.Weight)).ToList();
            var stored = existing.Select(c => (c.CriterionId, (decimal?)c.WeightPercent)).ToList();
            if (posted.Count > 0 && !posted.SequenceEqual(stored))
            {
                throw new BusinessException(CriteriaLockedMessage, nameof(CompetitionFormVm.Criteria));
            }
            return changes;
        }
        var rows = await CheckCriteriaAsync(form, existing.Select(c => c.CriterionId).ToList());
        var criterionNames = await _db.GradingCriteria.ToDictionaryAsync(c => c.Id, c => c.Name);
        foreach (var old in existing.Where(c => rows.All(r => r.CriterionId != c.CriterionId)))
        {
            _db.CompetitionCriteria.Remove(old);
            changes.Add($"Criterion removed: {old.Criterion.Name}");
        }
        for (var i = 0; i < rows.Count; i++)
        {
            var (criterionId, weight) = rows[i];
            var row = existing.FirstOrDefault(c => c.CriterionId == criterionId);
            if (row == null)
            {
                _db.CompetitionCriteria.Add(new CompetitionCriterion { CompetitionId = competitionId, CriterionId = criterionId, WeightPercent = weight, SortOrder = i });
                changes.Add($"Criterion added: {criterionNames[criterionId]} ({weight:0.##} %)");
                continue;
            }
            if (row.WeightPercent != weight)
            {
                changes.Add($"Criterion weight: {row.Criterion.Name} {row.WeightPercent:0.##} % → {weight:0.##} %");
            }
            row.WeightPercent = weight;
            row.SortOrder = i;
        }
        return changes;
    }
}
