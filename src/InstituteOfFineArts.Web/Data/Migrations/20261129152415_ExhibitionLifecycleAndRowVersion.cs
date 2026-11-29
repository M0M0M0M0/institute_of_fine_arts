using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExhibitionLifecycleAndRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_entry_active_submission",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_reject",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_status",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_exhibition_status",
                table: "exhibition");

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "judge_evaluation",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "exhibition_entry",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cancel_reason",
                table: "exhibition",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "cancelled_at",
                table: "exhibition",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "exhibition",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "award_issued",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_entry_submission_exhibition",
                table: "exhibition_entry",
                columns: new[] { "submission_id", "exhibition_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_reject",
                table: "exhibition_entry",
                sql: "[status] NOT IN ('REJECTED','WITHDRAWN') OR [reject_reason] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_status",
                table: "exhibition_entry",
                sql: "[status] IN ('PENDING','ACCEPTED','REJECTED','SOLD','UNSOLD','WITHDRAWN')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_exhibition_cancel",
                table: "exhibition",
                sql: "([status] = 'CANCELLED' AND [cancelled_at] IS NOT NULL AND [cancel_reason] IS NOT NULL) OR ([status] <> 'CANCELLED' AND [cancelled_at] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_exhibition_status",
                table: "exhibition",
                sql: "[status] IN ('UPCOMING','ONGOING','FINISHED','CANCELLED')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_entry_submission_exhibition",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_reject",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_entry_status",
                table: "exhibition_entry");

            migrationBuilder.DropCheckConstraint(
                name: "CK_exhibition_cancel",
                table: "exhibition");

            migrationBuilder.DropCheckConstraint(
                name: "CK_exhibition_status",
                table: "exhibition");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "judge_evaluation");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "exhibition_entry");

            migrationBuilder.DropColumn(
                name: "cancel_reason",
                table: "exhibition");

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                table: "exhibition");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "exhibition");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "award_issued");

            migrationBuilder.CreateIndex(
                name: "UX_entry_active_submission",
                table: "exhibition_entry",
                column: "submission_id",
                unique: true,
                filter: "[status] IN ('PENDING','ACCEPTED')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_reject",
                table: "exhibition_entry",
                sql: "[status] <> 'REJECTED' OR [reject_reason] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_entry_status",
                table: "exhibition_entry",
                sql: "[status] IN ('PENDING','ACCEPTED','REJECTED','SOLD','UNSOLD')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_exhibition_status",
                table: "exhibition",
                sql: "[status] IN ('UPCOMING','ONGOING','FINISHED')");
        }
    }
}
