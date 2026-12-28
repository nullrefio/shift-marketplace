using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class SwapAndFavoriteFacility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "swap_needs_approval",
                table: "facility",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "clinician_favorite_facility",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_clinician_favorite_facility", x => x.id);
                    table.ForeignKey(
                        name: "fk_clinician_favorite_facility_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_clinician_favorite_facility_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shift_swap",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offered_by_clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                    offered_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    taker_clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                    taken_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    decided_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    new_booking_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_swap", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_swap_booking_booking_id",
                        column: x => x.booking_id,
                        principalTable: "booking",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swap_clinician_offered_by_clinician_id",
                        column: x => x.offered_by_clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swap_clinician_taker_clinician_id",
                        column: x => x.taker_clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swap_shift_shift_id",
                        column: x => x.shift_id,
                        principalTable: "shift",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_clinician_favorite_facility_clinician_id_facility_id",
                table: "clinician_favorite_facility",
                columns: new[] { "clinician_id", "facility_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_clinician_favorite_facility_facility_id",
                table: "clinician_favorite_facility",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicianFavoriteFacility_Id",
                table: "clinician_favorite_facility",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swap_booking_id",
                table: "shift_swap",
                column: "booking_id",
                unique: true,
                filter: "status IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swap_offered_by_clinician_id",
                table: "shift_swap",
                column: "offered_by_clinician_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swap_shift_id_status",
                table: "shift_swap",
                columns: new[] { "shift_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_shift_swap_taker_clinician_id",
                table: "shift_swap",
                column: "taker_clinician_id");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftSwap_Id",
                table: "shift_swap",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clinician_favorite_facility");

            migrationBuilder.DropTable(
                name: "shift_swap");

            migrationBuilder.DropColumn(
                name: "swap_needs_approval",
                table: "facility");
        }
    }
}
