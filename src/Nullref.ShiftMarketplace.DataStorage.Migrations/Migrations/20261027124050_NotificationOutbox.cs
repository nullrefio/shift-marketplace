using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class NotificationOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "outbox_message_id",
                table: "notification_log",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "sms_opted_in",
                table: "clinician",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "message_template",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                    body_text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, collation: "ci_collation"),
                    body_html = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true, collation: "ci_collation"),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_message_template", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "notification_outbox",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                    recipient_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    channel = table.Column<int>(type: "integer", nullable: false),
                    to_address = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                    subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                    body_text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false, collation: "ci_collation"),
                    body_html = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: true, collation: "ci_collation"),
                    template_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                    status = table.Column<int>(type: "integer", nullable: false),
                    provider_message_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                    queued_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    not_before_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sent_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    delivered_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification_outbox", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "short_link",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false, collation: "ci_collation"),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_short_link", x => x.id);
                    table.ForeignKey(
                        name: "fk_short_link_shift_shift_id",
                        column: x => x.shift_id,
                        principalTable: "shift",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_message_template_kind_channel",
                table: "message_template",
                columns: new[] { "kind", "channel" });

            migrationBuilder.CreateIndex(
                name: "IX_MessageTemplate_Id",
                table: "message_template",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_clinician_id_queued_timestamp",
                table: "notification_outbox",
                columns: new[] { "clinician_id", "queued_timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_recipient_user_id",
                table: "notification_outbox",
                column: "recipient_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_shift_id",
                table: "notification_outbox",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_status_not_before_timestamp",
                table: "notification_outbox",
                columns: new[] { "status", "not_before_timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_Id",
                table: "notification_outbox",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_short_link_code",
                table: "short_link",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_short_link_shift_id",
                table: "short_link",
                column: "shift_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShortLink_Id",
                table: "short_link",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "message_template");

            migrationBuilder.DropTable(
                name: "notification_outbox");

            migrationBuilder.DropTable(
                name: "short_link");

            migrationBuilder.DropColumn(
                name: "outbox_message_id",
                table: "notification_log");

            migrationBuilder.DropColumn(
                name: "sms_opted_in",
                table: "clinician");
        }
    }
}
