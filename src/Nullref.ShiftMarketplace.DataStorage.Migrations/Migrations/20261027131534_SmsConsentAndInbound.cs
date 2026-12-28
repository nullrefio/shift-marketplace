using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class SmsConsentAndInbound : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "contact_consent",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    granted = table.Column<bool>(type: "boolean", nullable: false),
                    disclosure_version = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, collation: "ci_collation"),
                    phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, collation: "ci_collation"),
                    source = table.Column<int>(type: "integer", nullable: false),
                    recorded_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_contact_consent", x => x.id);
                    table.ForeignKey(
                        name: "fk_contact_consent_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sms_inbound",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    provider_message_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                    from_phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, collation: "ci_collation"),
                    to_phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, collation: "ci_collation"),
                    body = table.Column<string>(type: "character varying(1600)", maxLength: 1600, nullable: false, collation: "ci_collation"),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                    keyword = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, collation: "ci_collation"),
                    outcome = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reply_outbox_id = table.Column<Guid>(type: "uuid", nullable: true),
                    received_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sms_inbound", x => x.id);
                    table.ForeignKey(
                        name: "fk_sms_inbound_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_contact_consent_clinician_id_recorded_timestamp",
                table: "contact_consent",
                columns: new[] { "clinician_id", "recorded_timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ContactConsent_Id",
                table: "contact_consent",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_sms_inbound_clinician_id_received_timestamp",
                table: "sms_inbound",
                columns: new[] { "clinician_id", "received_timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_sms_inbound_provider_message_id",
                table: "sms_inbound",
                column: "provider_message_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SmsInbound_Id",
                table: "sms_inbound",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contact_consent");

            migrationBuilder.DropTable(
                name: "sms_inbound");
        }
    }
}
