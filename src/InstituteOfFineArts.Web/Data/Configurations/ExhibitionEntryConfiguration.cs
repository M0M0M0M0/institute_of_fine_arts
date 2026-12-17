using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InstituteOfFineArts.Web.Data.Configurations;

/// <summary>
/// EF Core configuration of table exhibition_entry: column types, keys, CHECK constraints, indexes and relationships.
/// Design: docs/plan/02_Kien_truc_Cong_nghe_CSDL.md section 6.2.
/// </summary>
public class ExhibitionEntryConfiguration : IEntityTypeConfiguration<ExhibitionEntry>
{
    /// <summary>Applies the configuration to the ExhibitionEntry entity.</summary>
    public void Configure(EntityTypeBuilder<ExhibitionEntry> b)
    {
        // Money, status and sale rules (BR-41, BR-44, BR-45)
        b.ToTable("exhibition_entry", t =>
        {
            t.HasCheckConstraint("CK_entry_status", "[status] IN ('PENDING','ACCEPTED','REJECTED','SOLD','UNSOLD','WITHDRAWN')");
            // BR-41 / BR-55: no price = shown only, not for sale; such a painting is never sold
            t.HasCheckConstraint("CK_entry_asking_price", "[asking_price] IS NULL OR [asking_price] > 0");
            t.HasCheckConstraint("CK_entry_for_sale", "[status] NOT IN ('SOLD','UNSOLD') OR [asking_price] IS NOT NULL");
            t.HasCheckConstraint("CK_entry_sold_price", "[sold_price] IS NULL OR [sold_price] > 0");
            t.HasCheckConstraint("CK_entry_paid_amount", "[paid_amount] IS NULL OR [paid_amount] >= 0");
            t.HasCheckConstraint("CK_entry_paid_date", "[paid_date] IS NULL OR [sold_date] IS NULL OR [paid_date] >= [sold_date]");
            // A sold painting must have a sale price, sale date and buyer
            t.HasCheckConstraint("CK_entry_sold", "[status] <> 'SOLD' OR ([sold_price] IS NOT NULL AND [sold_date] IS NOT NULL AND [customer_id] IS NOT NULL)");
            // Payment to the student can only be recorded for a sold painting, with amount and date
            t.HasCheckConstraint("CK_entry_paid", "[paid_to_student] = 0 OR ([status] = 'SOLD' AND [paid_amount] IS NOT NULL AND [paid_date] IS NOT NULL)");
            // A rejected or withdrawn entry must have a reason
            t.HasCheckConstraint("CK_entry_reject", "[status] NOT IN ('REJECTED','WITHDRAWN') OR [reject_reason] IS NOT NULL");
        });

        // Column types
        b.Property(x => x.AskingPrice).HasPrecision(18, 2);
        b.Property(x => x.SoldPrice).HasPrecision(18, 2);
        b.Property(x => x.PaidAmount).HasPrecision(18, 2);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.RejectReason).HasMaxLength(500);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.ForSale);

        // TC-M09-04: a painting is sent at most once to the same exhibition. BR-43 (decided 29/11/2026): it may be
        // proposed to several exhibitions at once; only acceptances at exhibitions held at the same time exclude each
        // other, which an index cannot express (checked by ExhibitionEntryRules under a lock on the submission row).
        b.HasIndex(x => new { x.SubmissionId, x.ExhibitionId }).IsUnique()
            .HasDatabaseName("UX_entry_submission_exhibition");
        b.HasIndex(x => new { x.ExhibitionId, x.Status }).HasDatabaseName("IX_entry_exhibition_status");

        // Relationships to exhibition, submission, buyer, proposer and reviewer
        b.HasOne(x => x.Exhibition).WithMany(e => e.Entries)
            .HasForeignKey(x => x.ExhibitionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Submission).WithMany(s => s.ExhibitionEntries)
            .HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Customer).WithMany(c => c.Purchases)
            .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ProposedByAccount).WithMany()
            .HasForeignKey(x => x.ProposedBy).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ReviewedByStaff).WithMany()
            .HasForeignKey(x => x.ReviewedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
