using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.ShiftMarketplace.DataStorage.Migrations.Migrations;

/// <inheritdoc />
[DbContext(typeof(DataMigrationContext))]
[Migration("20261025075652_InitialCreate")]
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False");

        migrationBuilder.CreateTable(
            name: "app_user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                password_hash = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, collation: "ci_collation"),
                display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                role = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                last_login_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_app_user", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "facility",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                time_zone_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci_collation"),
                address_line1 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                latitude = table.Column<double>(type: "numeric(18,4)", nullable: true),
                longitude = table.Column<double>(type: "numeric(18,4)", nullable: true),
                contact_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true, collation: "ci_collation"),
                claim_mode = table.Column<int>(type: "integer", nullable: false),
                clinician_cancel_window_hours = table.Column<int>(type: "integer", nullable: false),
                facility_cancel_window_hours = table.Column<int>(type: "integer", nullable: false),
                facility_cancel_fee_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                late_check_in_grace_minutes = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "clinician",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                app_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true, collation: "ci_collation"),
                phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true, collation: "ci_collation"),
                npi = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                discipline = table.Column<int>(type: "integer", nullable: false),
                worker_type = table.Column<int>(type: "integer", nullable: false),
                home_postal_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                home_state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                home_latitude = table.Column<double>(type: "numeric(18,4)", nullable: true),
                home_longitude = table.Column<double>(type: "numeric(18,4)", nullable: true),
                travel_radius_miles = table.Column<int>(type: "integer", nullable: false),
                time_zone_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci_collation"),
                reliability_score = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clinician", x => x.id);
                table.ForeignKey(
                    name: "fk_clinician_app_user_app_user_id",
                    column: x => x.app_user_id,
                    principalTable: "app_user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "device_token",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                app_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                token = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                platform = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_device_token", x => x.id);
                table.ForeignKey(
                    name: "fk_device_token_app_user_app_user_id",
                    column: x => x.app_user_id,
                    principalTable: "app_user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "facility_unit",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                unit_type = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility_unit", x => x.id);
                table.ForeignKey(
                    name: "fk_facility_unit_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "facility_user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                app_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility_user", x => x.id);
                table.ForeignKey(
                    name: "fk_facility_user_app_user_app_user_id",
                    column: x => x.app_user_id,
                    principalTable: "app_user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_facility_user_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "rate_card",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                discipline = table.Column<int>(type: "integer", nullable: false),
                shift_type = table.Column<int>(type: "integer", nullable: false),
                bill_rate = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                pay_rate = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_rate_card", x => x.id);
                table.ForeignKey(
                    name: "fk_rate_card_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "clinician_availability",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                day_of_week = table.Column<int>(type: "integer", nullable: true),
                start_minute_of_day = table.Column<int>(type: "integer", nullable: true),
                end_minute_of_day = table.Column<int>(type: "integer", nullable: true),
                blackout_start_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                blackout_end_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clinician_availability", x => x.id);
                table.ForeignKey(
                    name: "fk_clinician_availability_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "clinician_credential_snapshot",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_type = table.Column<int>(type: "integer", nullable: false),
                certification = table.Column<int>(type: "integer", nullable: true),
                discipline = table.Column<int>(type: "integer", nullable: true),
                state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                source_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clinician_credential_snapshot", x => x.id);
                table.ForeignKey(
                    name: "fk_clinician_credential_snapshot_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "clinician_unit_experience",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                unit_type = table.Column<int>(type: "integer", nullable: false),
                years = table.Column<int>(type: "integer", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clinician_unit_experience", x => x.id);
                table.ForeignKey(
                    name: "fk_clinician_unit_experience_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "facility_clinician_block",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility_clinician_block", x => x.id);
                table.ForeignKey(
                    name: "fk_facility_clinician_block_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_facility_clinician_block_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "facility_favorite",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility_favorite", x => x.id);
                table.ForeignKey(
                    name: "fk_facility_favorite_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_facility_favorite_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "shift",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                discipline = table.Column<int>(type: "integer", nullable: false),
                start_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                end_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                time_zone_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci_collation"),
                shift_type = table.Column<int>(type: "integer", nullable: false),
                unpaid_break_minutes = table.Column<int>(type: "integer", nullable: false),
                required_certifications = table.Column<string>(type: "jsonb", nullable: false),
                minimum_unit_experience_years = table.Column<int>(type: "integer", nullable: false),
                bill_rate = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                pay_rate = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                incentive_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                incentive_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                claim_mode = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true, collation: "ci_collation"),
                posted_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancelled_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancellation_reason = table.Column<int>(type: "integer", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shift", x => x.id);
                table.ForeignKey(
                    name: "fk_shift_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_shift_facility_unit_facility_unit_id",
                    column: x => x.facility_unit_id,
                    principalTable: "facility_unit",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "booking",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                booked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                check_in_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                check_out_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancelled_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                cancellation_reason = table.Column<int>(type: "integer", nullable: true),
                cancellation_fee_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                reminder_sent_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                eligibility_recheck_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                source_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_booking", x => x.id);
                table.ForeignKey(
                    name: "fk_booking_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_booking_shift_shift_id",
                    column: x => x.shift_id,
                    principalTable: "shift",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "notification_log",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                recipient_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                shift_id = table.Column<Guid>(type: "uuid", nullable: true),
                kind = table.Column<int>(type: "integer", nullable: false),
                channel = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                sent_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notification_log", x => x.id);
                table.ForeignKey(
                    name: "fk_notification_log_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_notification_log_shift_shift_id",
                    column: x => x.shift_id,
                    principalTable: "shift",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "shift_request",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                shift_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                requested_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                decided_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shift_request", x => x.id);
                table.ForeignKey(
                    name: "fk_shift_request_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_shift_request_shift_shift_id",
                    column: x => x.shift_id,
                    principalTable: "shift",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "reliability_event",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                booking_id = table.Column<Guid>(type: "uuid", nullable: true),
                kind = table.Column<int>(type: "integer", nullable: false),
                occurred_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_reliability_event", x => x.id);
                table.ForeignKey(
                    name: "fk_reliability_event_booking_booking_id",
                    column: x => x.booking_id,
                    principalTable: "booking",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_reliability_event_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "shift_rating",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                rated_party = table.Column<int>(type: "integer", nullable: false),
                stars = table.Column<int>(type: "integer", nullable: false),
                note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_shift_rating", x => x.id);
                table.ForeignKey(
                    name: "fk_shift_rating_booking_booking_id",
                    column: x => x.booking_id,
                    principalTable: "booking",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "timesheet_push",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                last_attempt_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_timesheet_push", x => x.id);
                table.ForeignKey(
                    name: "fk_timesheet_push_booking_booking_id",
                    column: x => x.booking_id,
                    principalTable: "booking",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_app_user_email",
            table: "app_user",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_app_user_is_active",
            table: "app_user",
            column: "is_active");

        migrationBuilder.CreateIndex(
            name: "IX_AppUser_Id",
            table: "app_user",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_booking_clinician_id_status",
            table: "booking",
            columns: new[] { "clinician_id", "status" });

        migrationBuilder.CreateIndex(
            name: "IX_Booking_Id",
            table: "booking",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_booking_shift_id",
            table: "booking",
            column: "shift_id",
            unique: true,
            filter: "status IN (1, 2, 3)");

        migrationBuilder.CreateIndex(
            name: "ix_booking_shift_id_status",
            table: "booking",
            columns: new[] { "shift_id", "status" });

        migrationBuilder.CreateIndex(
            name: "ix_clinician_app_user_id",
            table: "clinician",
            column: "app_user_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_clinician_discipline",
            table: "clinician",
            column: "discipline");

        migrationBuilder.CreateIndex(
            name: "IX_Clinician_Id",
            table: "clinician",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_last_name",
            table: "clinician",
            column: "last_name");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_npi",
            table: "clinician",
            column: "npi");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_availability_clinician_id",
            table: "clinician_availability",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "IX_ClinicianAvailability_Id",
            table: "clinician_availability",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_credential_snapshot_clinician_id",
            table: "clinician_credential_snapshot",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "IX_ClinicianCredentialSnapshot_Id",
            table: "clinician_credential_snapshot",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_unit_experience_clinician_id_unit_type",
            table: "clinician_unit_experience",
            columns: new[] { "clinician_id", "unit_type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ClinicianUnitExperience_Id",
            table: "clinician_unit_experience",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_device_token_app_user_id",
            table: "device_token",
            column: "app_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_device_token_token",
            table: "device_token",
            column: "token",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DeviceToken_Id",
            table: "device_token",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "IX_Facility_Id",
            table: "facility",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_name",
            table: "facility",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "ix_facility_state",
            table: "facility",
            column: "state");

        migrationBuilder.CreateIndex(
            name: "ix_facility_clinician_block_clinician_id",
            table: "facility_clinician_block",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_clinician_block_facility_id_clinician_id",
            table: "facility_clinician_block",
            columns: new[] { "facility_id", "clinician_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FacilityClinicianBlock_Id",
            table: "facility_clinician_block",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_favorite_clinician_id",
            table: "facility_favorite",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_favorite_facility_id_clinician_id",
            table: "facility_favorite",
            columns: new[] { "facility_id", "clinician_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FacilityFavorite_Id",
            table: "facility_favorite",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_unit_facility_id_name",
            table: "facility_unit",
            columns: new[] { "facility_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FacilityUnit_Id",
            table: "facility_unit",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_user_app_user_id",
            table: "facility_user",
            column: "app_user_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_facility_user_facility_id",
            table: "facility_user",
            column: "facility_id");

        migrationBuilder.CreateIndex(
            name: "IX_FacilityUser_Id",
            table: "facility_user",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_notification_log_clinician_id_sent_timestamp",
            table: "notification_log",
            columns: new[] { "clinician_id", "sent_timestamp" });

        migrationBuilder.CreateIndex(
            name: "ix_notification_log_recipient_user_id",
            table: "notification_log",
            column: "recipient_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_notification_log_shift_id",
            table: "notification_log",
            column: "shift_id");

        migrationBuilder.CreateIndex(
            name: "IX_NotificationLog_Id",
            table: "notification_log",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_rate_card_facility_id_discipline_shift_type",
            table: "rate_card",
            columns: new[] { "facility_id", "discipline", "shift_type" });

        migrationBuilder.CreateIndex(
            name: "IX_RateCard_Id",
            table: "rate_card",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_reliability_event_booking_id",
            table: "reliability_event",
            column: "booking_id");

        migrationBuilder.CreateIndex(
            name: "ix_reliability_event_clinician_id",
            table: "reliability_event",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "IX_ReliabilityEvent_Id",
            table: "reliability_event",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_shift_facility_id_start_timestamp",
            table: "shift",
            columns: new[] { "facility_id", "start_timestamp" });

        migrationBuilder.CreateIndex(
            name: "ix_shift_facility_unit_id",
            table: "shift",
            column: "facility_unit_id");

        migrationBuilder.CreateIndex(
            name: "IX_Shift_Id",
            table: "shift",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_shift_status_discipline",
            table: "shift",
            columns: new[] { "status", "discipline" });

        migrationBuilder.CreateIndex(
            name: "ix_shift_rating_booking_id_rated_party",
            table: "shift_rating",
            columns: new[] { "booking_id", "rated_party" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShiftRating_Id",
            table: "shift_rating",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_shift_request_clinician_id",
            table: "shift_request",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_shift_request_shift_id_clinician_id",
            table: "shift_request",
            columns: new[] { "shift_id", "clinician_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ShiftRequest_Id",
            table: "shift_request",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_timesheet_push_booking_id",
            table: "timesheet_push",
            column: "booking_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_timesheet_push_status",
            table: "timesheet_push",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_TimesheetPush_Id",
            table: "timesheet_push",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "clinician_availability");

        migrationBuilder.DropTable(
            name: "clinician_credential_snapshot");

        migrationBuilder.DropTable(
            name: "clinician_unit_experience");

        migrationBuilder.DropTable(
            name: "device_token");

        migrationBuilder.DropTable(
            name: "facility_clinician_block");

        migrationBuilder.DropTable(
            name: "facility_favorite");

        migrationBuilder.DropTable(
            name: "facility_user");

        migrationBuilder.DropTable(
            name: "notification_log");

        migrationBuilder.DropTable(
            name: "rate_card");

        migrationBuilder.DropTable(
            name: "reliability_event");

        migrationBuilder.DropTable(
            name: "shift_rating");

        migrationBuilder.DropTable(
            name: "shift_request");

        migrationBuilder.DropTable(
            name: "timesheet_push");

        migrationBuilder.DropTable(
            name: "booking");

        migrationBuilder.DropTable(
            name: "clinician");

        migrationBuilder.DropTable(
            name: "shift");

        migrationBuilder.DropTable(
            name: "app_user");

        migrationBuilder.DropTable(
            name: "facility_unit");

        migrationBuilder.DropTable(
            name: "facility");
    }
}
