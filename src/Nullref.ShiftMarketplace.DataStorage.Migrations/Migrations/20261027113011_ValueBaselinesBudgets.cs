using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class ValueBaselinesBudgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "facility_budget",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_budget", x => x.id);
                    table.ForeignKey(
                        name: "fk_facility_budget_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_facility_budget_facility_unit_facility_unit_id",
                        column: x => x.facility_unit_id,
                        principalTable: "facility_unit",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "facility_cost_baseline",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    discipline = table.Column<int>(type: "integer", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    hourly_cost = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    label = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci_collation"),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_cost_baseline", x => x.id);
                    table.ForeignKey(
                        name: "fk_facility_cost_baseline_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_facility_budget_facility_id_facility_unit_id_month",
                table: "facility_budget",
                columns: new[] { "facility_id", "facility_unit_id", "month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_facility_budget_facility_unit_id",
                table: "facility_budget",
                column: "facility_unit_id");

            migrationBuilder.CreateIndex(
                name: "IX_FacilityBudget_Id",
                table: "facility_budget",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_cost_baseline_facility_id_discipline_effective_from",
                table: "facility_cost_baseline",
                columns: new[] { "facility_id", "discipline", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacilityCostBaseline_Id",
                table: "facility_cost_baseline",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "facility_budget");

            migrationBuilder.DropTable(
                name: "facility_cost_baseline");
        }
    }
}
