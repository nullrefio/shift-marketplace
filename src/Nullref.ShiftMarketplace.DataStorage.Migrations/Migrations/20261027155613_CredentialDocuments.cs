using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class CredentialDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "last_reminder_days",
                table: "clinician_credential_snapshot",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "onboarded_timestamp",
                table: "clinician",
                type: "timestamp with time zone",
                nullable: true);
            // Clinicians who exist now were set up by staff, so the first-sign-in wizard is not for them.
            migrationBuilder.Sql("UPDATE clinician SET onboarded_timestamp = now()");


            migrationBuilder.CreateTable(
                name: "credential_document",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    credential_type = table.Column<int>(type: "integer", nullable: false),
                    certification = table.Column<int>(type: "integer", nullable: true),
                    discipline = table.Column<int>(type: "integer", nullable: true),
                    state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                    expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                    file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                    size_bytes = table.Column<int>(type: "integer", nullable: false),
                    storage_key = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    uploaded_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reject_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                    credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credential_document", x => x.id);
                    table.ForeignKey(
                        name: "fk_credential_document_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stored_document",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    content = table.Column<byte[]>(type: "bytea", maxLength: 5242880, nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stored_document", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_credential_document_clinician_id",
                table: "credential_document",
                column: "clinician_id");

            migrationBuilder.CreateIndex(
                name: "ix_credential_document_status",
                table: "credential_document",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_CredentialDocument_Id",
                table: "credential_document",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "IX_StoredDocument_Id",
                table: "stored_document",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credential_document");

            migrationBuilder.DropTable(
                name: "stored_document");

            migrationBuilder.DropColumn(
                name: "last_reminder_days",
                table: "clinician_credential_snapshot");

            migrationBuilder.DropColumn(
                name: "onboarded_timestamp",
                table: "clinician");
        }
    }
}
