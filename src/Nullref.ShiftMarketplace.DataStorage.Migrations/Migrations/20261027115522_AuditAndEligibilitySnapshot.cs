using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AuditAndEligibilitySnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "eligibility_snapshot_json",
                table: "booking",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.CreateTable(
                name: "audit_event",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true, collation: "ci_collation"),
                    action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false, collation: "ci_collation"),
                    entity_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci_collation"),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                    summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                    created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                    modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_event", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_action",
                table: "audit_event",
                column: "action");

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_actor_user_id",
                table: "audit_event",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_entity_type",
                table: "audit_event",
                column: "entity_type");

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_facility_id",
                table: "audit_event",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_event_occurred_timestamp",
                table: "audit_event",
                column: "occurred_timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvent_Id",
                table: "audit_event",
                column: "id");

            // Append-only at the database as well as in DataContext: nothing, including a script run by hand, may change or remove an audit row.
            migrationBuilder.Sql(@"CREATE FUNCTION audit_event_append_only() RETURNS trigger AS $$
BEGIN
    RAISE EXCEPTION 'audit_event is append-only';
END;
$$ LANGUAGE plpgsql;");
            migrationBuilder.Sql("CREATE TRIGGER audit_event_no_change BEFORE UPDATE OR DELETE ON audit_event FOR EACH ROW EXECUTE FUNCTION audit_event_append_only();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS audit_event_no_change ON audit_event;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS audit_event_append_only();");

            migrationBuilder.DropTable(
                name: "audit_event");

            migrationBuilder.DropColumn(
                name: "eligibility_snapshot_json",
                table: "booking");
        }
    }
}
