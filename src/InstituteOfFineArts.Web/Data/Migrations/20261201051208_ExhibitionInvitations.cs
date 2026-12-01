using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstituteOfFineArts.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExhibitionInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exhibition_invitation",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    exhibition_id = table.Column<long>(type: "bigint", nullable: false),
                    submission_id = table.Column<long>(type: "bigint", nullable: false),
                    invited_by = table.Column<long>(type: "bigint", nullable: false),
                    message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    respond_by = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    responded_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    decline_reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    entry_id = table.Column<long>(type: "bigint", nullable: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSDATETIME()"),
                    updated_at = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_exhibition_invitation", x => x.id);
                    table.CheckConstraint("CK_invitation_status", "[status] IN ('PENDING','ACCEPTED','DECLINED','WITHDRAWN','EXPIRED')");
                    table.ForeignKey(
                        name: "fk_exhibition_invitation_exhibition_entry_entry_id",
                        column: x => x.entry_id,
                        principalTable: "exhibition_entry",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_exhibition_invitation_exhibition_exhibition_id",
                        column: x => x.exhibition_id,
                        principalTable: "exhibition",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_exhibition_invitation_staff_profiles_invited_by",
                        column: x => x.invited_by,
                        principalTable: "staff_profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_exhibition_invitation_submissions_submission_id",
                        column: x => x.submission_id,
                        principalTable: "submission",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_exhibition_invitation_entry_id",
                table: "exhibition_invitation",
                column: "entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_exhibition_invitation_invited_by",
                table: "exhibition_invitation",
                column: "invited_by");

            migrationBuilder.CreateIndex(
                name: "IX_invitation_exhibition_status",
                table: "exhibition_invitation",
                columns: new[] { "exhibition_id", "status" });

            migrationBuilder.CreateIndex(
                name: "UX_invitation_pending",
                table: "exhibition_invitation",
                columns: new[] { "submission_id", "exhibition_id" },
                unique: true,
                filter: "[status] = 'PENDING'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "exhibition_invitation");
        }
    }
}
