using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessHome.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompleteOperationsAndSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_canceled",
                table: "class_schedules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "failed_login_attempts",
                table: "accounts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "accounts",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "lockout_end_utc",
                table: "accounts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "inquiries",
                columns: table => new
                {
                    inquiry_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    member_id = table.Column<int>(type: "int", nullable: false),
                    recipient_role = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    trainer_id = table.Column<int>(type: "int", nullable: true),
                    subject = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    message = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: false),
                    submitted_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    status = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    reply_message = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    replied_utc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inquiries", x => x.inquiry_id);
                    table.ForeignKey(
                        name: "FK_inquiries_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inquiries_trainers",
                        column: x => x.trainer_id,
                        principalTable: "trainers",
                        principalColumn: "trainer_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "member_assessment_history",
                columns: table => new
                {
                    history_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    member_id = table.Column<int>(type: "int", nullable: false),
                    height_cm = table.Column<short>(type: "smallint", nullable: false),
                    weight_kg = table.Column<short>(type: "smallint", nullable: false),
                    activity_level = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    calorie_goal = table.Column<short>(type: "smallint", nullable: false),
                    recorded_utc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_assessment_history", x => x.history_id);
                    table.ForeignKey(
                        name: "FK_member_assessment_history_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_account_revoked",
                table: "user_sessions",
                columns: new[] { "account_id", "revoked_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_members_plan_expiry",
                table: "members",
                column: "plan_expiry");

            migrationBuilder.AddCheckConstraint(
                name: "CK_class_schedules_group_number",
                table: "class_schedules",
                sql: "group_number >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_class_schedules_time_order",
                table: "class_schedules",
                sql: "end_time > start_time");

            migrationBuilder.CreateIndex(
                name: "IX_inquiries_member_id",
                table: "inquiries",
                column: "member_id");

            migrationBuilder.CreateIndex(
                name: "IX_inquiries_recipient_status",
                table: "inquiries",
                columns: new[] { "recipient_role", "status", "submitted_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_inquiries_trainer_id",
                table: "inquiries",
                column: "trainer_id");

            migrationBuilder.CreateIndex(
                name: "IX_member_assessment_history_member_recorded",
                table: "member_assessment_history",
                columns: new[] { "member_id", "recorded_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inquiries");

            migrationBuilder.DropTable(
                name: "member_assessment_history");

            migrationBuilder.DropIndex(
                name: "IX_user_sessions_account_revoked",
                table: "user_sessions");

            migrationBuilder.DropIndex(
                name: "IX_members_plan_expiry",
                table: "members");

            migrationBuilder.DropCheckConstraint(
                name: "CK_class_schedules_group_number",
                table: "class_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_class_schedules_time_order",
                table: "class_schedules");

            migrationBuilder.DropColumn(
                name: "is_canceled",
                table: "class_schedules");

            migrationBuilder.DropColumn(
                name: "failed_login_attempts",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "lockout_end_utc",
                table: "accounts");
        }
    }
}
