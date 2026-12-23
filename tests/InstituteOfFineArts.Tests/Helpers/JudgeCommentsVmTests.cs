using InstituteOfFineArts.Web.Models.Enums;
using InstituteOfFineArts.Web.ViewModels.Common;

namespace InstituteOfFineArts.Tests.Helpers;

/// <summary>Lines of the comment table (_JudgeComments.cshtml).</summary>
public class JudgeCommentsVmTests
{
    [Fact]
    public void Kinds_OneLinePerJudge_EmptyTextsLeftOut()
    {
        var vm = new JudgeCommentsVm(Rating.BEST, [new("Judge 1", "Bold", null, " "), new("Judge 2", "Calm", "Busy", null)], "unused", null, null);

        var kinds = vm.Kinds().ToList();

        Assert.Equal(new[] { "Strengths", "Weaknesses" }, kinds.Select(k => k.Kind));
        Assert.Equal(new[] { ("Judge 1", "Bold"), ("Judge 2", "Calm") }, kinds[0].Lines.Select(l => (l.Judge!, l.Text)));
        Assert.Equal(("Judge 2", "Busy"), (kinds[1].Lines[0].Judge, kinds[1].Lines[0].Text));
    }

    [Fact]
    public void Kinds_NoJudges_UsesTheResult_WithTheReason()
    {
        var line = Assert.Single(new JudgeCommentsVm(Rating.DISQUALIFIED, [], null, "Copied", null).Kinds());

        Assert.Equal("Reason for disqualification", line.Kind);
        Assert.Equal((null, "Copied"), (line.Lines[0].Judge, line.Lines[0].Text));
        Assert.Empty(new JudgeCommentsVm(Rating.GOOD, [], null, null, null).Kinds());
    }
}
