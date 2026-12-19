using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InstituteOfFineArts.Web.Data.Configurations;

/// <summary>EF Core configuration of table competition_milestone: removed with its competition.</summary>
public class CompetitionMilestoneConfiguration : IEntityTypeConfiguration<CompetitionMilestone>
{
    /// <summary>Applies the configuration.</summary>
    public void Configure(EntityTypeBuilder<CompetitionMilestone> b)
    {
        b.ToTable("competition_milestone", t => t.HasCheckConstraint("CK_competition_milestone_type",
            "[type] IN ('OTHER','ANNOUNCED','GRADING_START','GRADING_END','RESULTS')"));
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsUnicode(false).HasDefaultValue(MilestoneType.OTHER);
        // Every type except OTHER at most once per competition (BR-29)
        b.HasIndex(x => new { x.CompetitionId, x.Type }).IsUnique().HasFilter("[type] <> 'OTHER'").HasDatabaseName("UX_competition_milestone_type");
        b.Property(x => x.Title).HasMaxLength(CompetitionMilestone_TitleMax).IsRequired();
        b.Property(x => x.Content).HasMaxLength(CompetitionMilestone_ContentMax);
        b.Property(x => x.Date).HasPrecision(0);
        b.HasIndex(x => new { x.CompetitionId, x.Date, x.SortOrder }).HasDatabaseName("IX_competition_milestone_date");
        b.HasOne(x => x.Competition).WithMany(c => c.Milestones).HasForeignKey(x => x.CompetitionId).OnDelete(DeleteBehavior.Cascade);
    }

    /// <summary>Longest title.</summary>
    public const int CompetitionMilestone_TitleMax = 100;

    /// <summary>Longest content.</summary>
    public const int CompetitionMilestone_ContentMax = 1000;
}
