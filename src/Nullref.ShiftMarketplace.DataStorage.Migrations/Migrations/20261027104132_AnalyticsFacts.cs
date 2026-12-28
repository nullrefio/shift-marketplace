using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AnalyticsFacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "eligible_count_at_post",
                table: "shift",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "filled_timestamp",
                table: "shift",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "shift_view",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                    viewed_on = table.Column<DateOnly>(type: "date", nullable: false),
                    viewed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_view", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_view_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_view_shift_shift_id",
                        column: x => x.shift_id,
                        principalTable: "shift",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_shift_view_clinician_id_shift_id_viewed_on",
                table: "shift_view",
                columns: new[] { "clinician_id", "shift_id", "viewed_on" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_shift_view_shift_id",
                table: "shift_view",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftView_Id",
                table: "shift_view",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shift_view");

            migrationBuilder.DropColumn(
                name: "eligible_count_at_post",
                table: "shift");

            migrationBuilder.DropColumn(
                name: "filled_timestamp",
                table: "shift");
        }
    }
}
