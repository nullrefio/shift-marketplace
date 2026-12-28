using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class ArrivalDetailsAndShiftMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "arrival_instructions",
                table: "facility_unit",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.AddColumn<string>(
                name: "parking_notes",
                table: "facility_unit",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.AddColumn<string>(
                name: "report_to_name",
                table: "facility_unit",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.AddColumn<string>(
                name: "report_to_phone",
                table: "facility_unit",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.AddColumn<string>(
                name: "orientation_note",
                table: "facility",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.CreateTable(
                name: "shift_message",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_role = table.Column<int>(type: "integer", nullable: false),
                    sender_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                    body = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false, collation: "ci_collation"),
                    sent_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_message", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_message_booking_booking_id",
                        column: x => x.booking_id,
                        principalTable: "booking",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_shift_message_booking_id_sent_timestamp",
                table: "shift_message",
                columns: new[] { "booking_id", "sent_timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftMessage_Id",
                table: "shift_message",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shift_message");

            migrationBuilder.DropColumn(
                name: "arrival_instructions",
                table: "facility_unit");

            migrationBuilder.DropColumn(
                name: "parking_notes",
                table: "facility_unit");

            migrationBuilder.DropColumn(
                name: "report_to_name",
                table: "facility_unit");

            migrationBuilder.DropColumn(
                name: "report_to_phone",
                table: "facility_unit");

            migrationBuilder.DropColumn(
                name: "orientation_note",
                table: "facility");
        }
    }
}
