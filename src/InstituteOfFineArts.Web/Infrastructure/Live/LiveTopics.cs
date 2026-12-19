using InstituteOfFineArts.Web.Models.Entities;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>
/// Names of the live signals and which ones a saved row gives. A signal only says WHAT changed ("competition:12"),
/// never the data: a page or app screen that listens to it loads itself again through its usual, permission-checked
/// request.
/// <list type="bullet">
/// <item><c>competitions</c> / <c>exhibitions</c>: something in the lists changed (one was added, edited, published…).</item>
/// <item><c>competition:{id}</c>, <c>submission:{id}</c>, <c>exhibition:{id}</c>, <c>entry:{id}</c> (exhibition entry),
/// <c>invitation:{id}</c>: one of them, or something under it.</item>
/// <item><c>clock</c>: a new day began, so statuses calculated from the dates may have moved (see LiveClockBackgroundService).</item>
/// <item><c>notifications</c>: sent only to the account whose notifications changed (a new one, or read elsewhere).</item>
/// </list>
/// </summary>
public static class LiveTopics
{
    public const string Competitions = "competitions";
    public const string Exhibitions = "exhibitions";
    public const string Clock = "clock";
    public const string Notifications = "notifications";

    public static string Competition(long id) => $"competition:{id}";
    public static string Submission(long id) => $"submission:{id}";
    public static string Exhibition(long id) => $"exhibition:{id}";
    public static string Entry(long id) => $"entry:{id}";
    public static string Invitation(long id) => $"invitation:{id}";

    /// <summary>The signals of the rows saved together, and the accounts whose notifications changed.</summary>
    /// <param name="changed">The entities added, modified or deleted by one save</param>
    public static (HashSet<string> Topics, HashSet<long> NotifiedAccounts) For(IEnumerable<object> changed)
    {
        var topics = new HashSet<string>();
        var accounts = new HashSet<long>();
        foreach (var entity in changed)
        {
            switch (entity)
            {
                case Competition c:
                    topics.Add(Competitions);
                    topics.Add(Competition(c.Id));
                    break;
                case CompetitionJudge j:
                    // A teacher's list of competitions to grade changes with the jury
                    topics.Add(Competitions);
                    topics.Add(Competition(j.CompetitionId));
                    break;
                case CompetitionAward a:
                    topics.Add(Competition(a.CompetitionId));
                    break;
                case CompetitionCriterion cc:
                    topics.Add(Competition(cc.CompetitionId));
                    break;
                case CompetitionMilestone m:
                    topics.Add(Competition(m.CompetitionId));
                    break;
                case Submission s:
                    topics.Add(Submission(s.Id));
                    topics.Add(Competition(s.CompetitionId));
                    break;
                case SubmissionImage i:
                    topics.Add(Submission(i.SubmissionId));
                    break;
                case JudgeEvaluation je:
                    topics.Add(Submission(je.SubmissionId));
                    break;
                case Evaluation e:
                    topics.Add(Submission(e.SubmissionId));
                    break;
                case AwardIssued ai:
                    topics.Add(Submission(ai.SubmissionId));
                    break;
                case Exhibition x:
                    topics.Add(Exhibitions);
                    topics.Add(Exhibition(x.Id));
                    break;
                case ExhibitionEntry en:
                    topics.Add(Exhibitions);
                    topics.Add(Entry(en.Id));
                    topics.Add(Exhibition(en.ExhibitionId));
                    topics.Add(Submission(en.SubmissionId));
                    break;
                case ExhibitionInvitation inv:
                    topics.Add(Exhibitions);
                    topics.Add(Invitation(inv.Id));
                    topics.Add(Exhibition(inv.ExhibitionId));
                    topics.Add(Submission(inv.SubmissionId));
                    break;
                case Notification n:
                    // New, or read on another device: that account's bell changes
                    accounts.Add(n.AccountId);
                    break;
            }
        }
        return (topics, accounts);
    }
}
