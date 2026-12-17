using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InstituteOfFineArts.Web.Data.Configurations;

/// <summary>
/// EF Core configuration of table submission: column types, keys, CHECK constraints, indexes and relationships.
/// Design: docs/plan/02_Kien_truc_Cong_nghe_CSDL.md section 6.2.
/// </summary>
public class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    /// <summary>Applies the configuration to the Submission entity.</summary>
    public void Configure(EntityTypeBuilder<Submission> b)
    {
        b.ToTable("submission", t =>
        {
            t.HasCheckConstraint("CK_submission_size", "[file_size] > 0");
            t.HasCheckConstraint("CK_submission_text_type", "[text_type] IN ('POEM','QUOTATION','STORY','OTHER')");
            // BR-55: a price only with an offer for sale, and then always above 0
            t.HasCheckConstraint("CK_submission_offer", "[exhibition_offer] IN ('NONE','DISPLAY','SALE')");
            t.HasCheckConstraint("CK_submission_offer_price",
                "([exhibition_offer] = 'SALE' AND [offer_price] > 0) OR ([exhibition_offer] <> 'SALE' AND [offer_price] IS NULL)");
        });

        // Column types and lengths according to BR-19
        b.Property(x => x.Title).HasMaxLength(150);
        b.Property(x => x.ImagePath).HasMaxLength(500).IsUnicode(false);
        b.Property(x => x.ThumbnailPath).HasMaxLength(500).IsUnicode(false);
        b.Property(x => x.OriginalFileName).HasMaxLength(255);
        b.Property(x => x.TextType).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        // Rich text (BR-50): HTML from the editor, NVARCHAR(MAX); the limits (4000 / 2000 characters of text, tags not
        // counted) are checked by SubmissionService
        b.Property(x => x.TextContent);
        b.Property(x => x.Description);
        b.Property(x => x.SubmittedAt).HasPrecision(0).HasDefaultValueSql("SYSDATETIME()");
        // Disqualified after publishing (review A7): reason and time, both null otherwise
        b.Property(x => x.DisqualifiedReason).HasMaxLength(1000);
        b.Property(x => x.DisqualifiedAt).HasPrecision(0);
        b.Property(x => x.ExhibitionOffer).HasConversion<string>().HasMaxLength(10).IsUnicode(false).HasDefaultValue(ExhibitionOffer.NONE);
        b.Property(x => x.OfferPrice).HasPrecision(18, 2);

        // At most one submission per student per competition (BR-15)
        b.HasIndex(x => new { x.CompetitionId, x.StudentId }).IsUnique().HasDatabaseName("UX_submission_competition_student");
        // Report of submissions within a date range for one competition
        b.HasIndex(x => new { x.CompetitionId, x.SubmittedAt }).HasDatabaseName("IX_submission_competition_submitted");
        b.HasIndex(x => x.StudentId).HasDatabaseName("IX_submission_student");

        // Relationships to competition and student
        b.HasOne(x => x.Competition).WithMany(c => c.Submissions)
            .HasForeignKey(x => x.CompetitionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Student).WithMany(s => s.Submissions)
            .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
