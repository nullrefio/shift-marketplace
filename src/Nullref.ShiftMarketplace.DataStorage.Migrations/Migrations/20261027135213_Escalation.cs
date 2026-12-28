using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Escalation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "radius_boost_percent",
                table: "shift",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "facility_escalation_policy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    incentive_cap = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_escalation_policy", x => x.id);
                    table.ForeignKey(
                        name: "fk_facility_escalation_policy_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "facility_escalation_step",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    action = table.Column<int>(type: "integer", nullable: false),
                    minutes_after_post = table.Column<int>(type: "integer", nullable: true),
                    minutes_before_start = table.Column<int>(type: "integer", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_escalation_step", x => x.id);
                    table.ForeignKey(
                        name: "fk_facility_escalation_step_facility_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facility",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shift_escalation_event",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<int>(type: "integer", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    applied_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    audience_count = table.Column<int>(type: "integer", nullable: false),
                    summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, collation: "ci_collation"),
                    is_history = table.Column<bool>(type: "boolean", nullable: false),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_escalation_event", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_escalation_event_shift_shift_id",
                        column: x => x.shift_id,
                        principalTable: "shift",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_facility_escalation_policy_facility_id",
                table: "facility_escalation_policy",
                column: "facility_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacilityEscalationPolicy_Id",
                table: "facility_escalation_policy",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_escalation_step_facility_id_action",
                table: "facility_escalation_step",
                columns: new[] { "facility_id", "action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacilityEscalationStep_Id",
                table: "facility_escalation_step",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_escalation_event_shift_id_action",
                table: "shift_escalation_event",
                columns: new[] { "shift_id", "action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftEscalationEvent_Id",
                table: "shift_escalation_event",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "facility_escalation_policy");

            migrationBuilder.DropTable(
                name: "facility_escalation_step");

            migrationBuilder.DropTable(
                name: "shift_escalation_event");

            migrationBuilder.DropColumn(
                name: "radius_boost_percent",
                table: "shift");
        }
    }
}
