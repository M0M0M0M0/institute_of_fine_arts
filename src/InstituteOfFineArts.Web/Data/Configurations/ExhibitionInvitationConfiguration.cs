using InstituteOfFineArts.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InstituteOfFineArts.Web.Data.Configurations;

/// <summary>EF Core configuration of table exhibition_invitation (BR-51).</summary>
public class ExhibitionInvitationConfiguration : IEntityTypeConfiguration<ExhibitionInvitation>
{
    /// <summary>Length of the message and of the decline reason.</summary>
    public const int MessageMax = 500, ReasonMax = 300;

    /// <summary>Applies the configuration to the ExhibitionInvitation entity.</summary>
    public void Configure(EntityTypeBuilder<ExhibitionInvitation> b)
    {
        b.ToTable("exhibition_invitation", t =>
            t.HasCheckConstraint("CK_invitation_status", "[status] IN ('PENDING','ACCEPTED','DECLINED','WITHDRAWN','EXPIRED')"));

        b.Property(x => x.Message).HasMaxLength(MessageMax);
        b.Property(x => x.DeclineReason).HasMaxLength(ReasonMax);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.RowVersion).IsRowVersion();

        // One open invitation per painting and exhibition
        b.HasIndex(x => new { x.SubmissionId, x.ExhibitionId }).IsUnique().HasFilter("[status] = 'PENDING'")
            .HasDatabaseName("UX_invitation_pending");
        b.HasIndex(x => new { x.ExhibitionId, x.Status }).HasDatabaseName("IX_invitation_exhibition_status");

        // An exhibition without artworks can be deleted: its invitations go with it
        b.HasOne(x => x.Exhibition).WithMany().HasForeignKey(x => x.ExhibitionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Submission).WithMany().HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.InvitedByStaff).WithMany().HasForeignKey(x => x.InvitedBy).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Entry).WithMany().HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.SetNull);
    }
}
