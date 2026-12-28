using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class GeofenceAndSignOff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "geofence_radius_meters",
                table: "facility",
                type: "integer",
                nullable: false,
                defaultValue: 400);

            migrationBuilder.AddColumn<DateTime>(
                name: "adjusted_end_timestamp",
                table: "booking",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "adjusted_start_timestamp",
                table: "booking",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_in_distance_meters",
                table: "booking",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "check_in_latitude",
                table: "booking",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "check_in_longitude",
                table: "booking",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_out_distance_meters",
                table: "booking",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "check_out_latitude",
                table: "booking",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "check_out_longitude",
                table: "booking",
                type: "numeric(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "outside_geofence",
                table: "booking",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "sign_off_note",
                table: "booking",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                collation: "ci_collation");

            migrationBuilder.AddColumn<bool>(
                name: "signed_off_automatically",
                table: "booking",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "signed_off_by_user_id",
                table: "booking",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "geofence_radius_meters",
                table: "facility");

            migrationBuilder.DropColumn(
                name: "adjusted_end_timestamp",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "adjusted_start_timestamp",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_in_distance_meters",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_in_latitude",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_in_longitude",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_out_distance_meters",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_out_latitude",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "check_out_longitude",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "outside_geofence",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "sign_off_note",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "signed_off_automatically",
                table: "booking");

            migrationBuilder.DropColumn(
                name: "signed_off_by_user_id",
                table: "booking");
        }
    }
}
