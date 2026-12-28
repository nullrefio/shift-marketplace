using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class FloatPool : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "float_pool_fee_per_hour",
                table: "facility",
                type: "numeric(12,2)",
                nullable: false,
                defaultValue: 3m);

            migrationBuilder.AddColumn<int>(
                name: "float_pool_first_minutes",
                table: "facility",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "worker_source",
                table: "booking",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "float_pool_member",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    home_unit_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    active_from = table.Column<DateOnly>(type: "date", nullable: false),
                    active_to = table.Column<DateOnly>(type: "date", nullable: true),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_float_pool_member", x => x.id);
                    table.ForeignKey(
                        name: "fk_float_pool_member_clinician_clinician_id",
                        column: x => x.clinician_id,
                        principalTable: "clinician",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_float_pool_member_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_float_pool_member_clinician_id",
                table: "float_pool_member",
                column: "clinician_id");

            migrationBuilder.CreateIndex(
                name: "ix_float_pool_member_facility_id_clinician_id",
                table: "float_pool_member",
                columns: new[] { "facility_id", "clinician_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FloatPoolMember_Id",
                table: "float_pool_member",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "float_pool_member");

            migrationBuilder.DropColumn(
                name: "float_pool_fee_per_hour",
                table: "facility");

            migrationBuilder.DropColumn(
                name: "float_pool_first_minutes",
                table: "facility");

            migrationBuilder.DropColumn(
                name: "worker_source",
                table: "booking");
        }
    }
}
