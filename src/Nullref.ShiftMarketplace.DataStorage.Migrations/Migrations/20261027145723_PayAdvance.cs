using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class PayAdvance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "payout_destination",
                table: "clinician",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Debit card ending 4242",
                collation: "ci_collation");

            migrationBuilder.AddColumn<DateTime>(
                name: "signed_off_timestamp",
                table: "booking",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pay_advance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    fee = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    requested_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    paid_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    destination_label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                    provider_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_advance", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_advance_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pay_advance_booking",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pay_advance_id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pay_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    advance_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pay_advance_booking", x => x.id);
                    table.ForeignKey(
                        name: "fk_pay_advance_booking_booking_booking_id",
                        column: x => x.booking_id,
                        principalTable: "booking",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pay_advance_booking_pay_advance_pay_advance_id",
                        column: x => x.pay_advance_id,
                        principalTable: "pay_advance",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pay_advance_clinician_id_requested_timestamp",
                table: "pay_advance",
                columns: new[] { "clinician_id", "requested_timestamp" });

            migrationBuilder.CreateIndex(
                name: "ix_pay_advance_status",
                table: "pay_advance",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_PayAdvance_Id",
                table: "pay_advance",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_pay_advance_booking_booking_id",
                table: "pay_advance_booking",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pay_advance_booking_pay_advance_id",
                table: "pay_advance_booking",
                column: "pay_advance_id");

            migrationBuilder.CreateIndex(
                name: "IX_PayAdvanceBooking_Id",
                table: "pay_advance_booking",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pay_advance_booking");

            migrationBuilder.DropTable(
                name: "pay_advance");

            migrationBuilder.DropColumn(
                name: "payout_destination",
                table: "clinician");

            migrationBuilder.DropColumn(
                name: "signed_off_timestamp",
                table: "booking");
        }
    }
}
