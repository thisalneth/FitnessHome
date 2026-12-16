using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitnessHome.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    account_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    role = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "varchar(256)", unicode: false, maxLength: 256, nullable: false),
                    created_utc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.account_id);
                });

            migrationBuilder.CreateTable(
                name: "admins",
                columns: table => new
                {
                    admin_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    first_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    last_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    nic = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admins", x => x.admin_id);
                });

            migrationBuilder.CreateTable(
                name: "trainers",
                columns: table => new
                {
                    trainer_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    first_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    last_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    dob = table.Column<DateOnly>(type: "date", nullable: false),
                    nic = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    gender = table.Column<string>(type: "varchar(6)", unicode: false, maxLength: 6, nullable: false),
                    email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    address = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    salary = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    specialization = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    hired_date = table.Column<DateOnly>(type: "date", nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trainers", x => x.trainer_id);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    session_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    account_id = table.Column<int>(type: "int", nullable: false),
                    token_hash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    machine_name = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false),
                    created_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    expires_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    revoked_utc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_sessions", x => x.session_id);
                    table.ForeignKey(
                        name: "FK_user_sessions_accounts",
                        column: x => x.account_id,
                        principalTable: "accounts",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "membership_plans",
                columns: table => new
                {
                    plan_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    trainer_id = table.Column<int>(type: "int", nullable: false),
                    plan_name = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    monthly_fee = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_plans", x => x.plan_id);
                    table.ForeignKey(
                        name: "FK_membership_plans_trainers",
                        column: x => x.trainer_id,
                        principalTable: "trainers",
                        principalColumn: "trainer_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "class_schedules",
                columns: table => new
                {
                    class_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    class_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    trainer_id = table.Column<int>(type: "int", nullable: false),
                    plan_id = table.Column<int>(type: "int", nullable: false),
                    group_number = table.Column<int>(type: "int", nullable: false),
                    class_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_class_schedules", x => x.class_id);
                    table.ForeignKey(
                        name: "FK_class_schedules_membership_plans",
                        column: x => x.plan_id,
                        principalTable: "membership_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_class_schedules_trainers",
                        column: x => x.trainer_id,
                        principalTable: "trainers",
                        principalColumn: "trainer_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "members",
                columns: table => new
                {
                    member_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    first_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    last_name = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    dob = table.Column<DateOnly>(type: "date", nullable: false),
                    nic = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    gender = table.Column<string>(type: "varchar(6)", unicode: false, maxLength: 6, nullable: false),
                    email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    address = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    ec_name = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    ec_phone = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    plan_id = table.Column<int>(type: "int", nullable: true),
                    plan_expiry = table.Column<DateOnly>(type: "date", nullable: true),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_members", x => x.member_id);
                    table.ForeignKey(
                        name: "FK_members_membership_plans",
                        column: x => x.plan_id,
                        principalTable: "membership_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "plan_benefits",
                columns: table => new
                {
                    benefit_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    plan_id = table.Column<int>(type: "int", nullable: false),
                    benefit = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plan_benefits", x => x.benefit_id);
                    table.ForeignKey(
                        name: "FK_plan_benefits_membership_plans",
                        column: x => x.plan_id,
                        principalTable: "membership_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "attendances",
                columns: table => new
                {
                    attendance_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    member_id = table.Column<int>(type: "int", nullable: false),
                    class_id = table.Column<int>(type: "int", nullable: false),
                    attendance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendances", x => x.attendance_id);
                    table.ForeignKey(
                        name: "FK_attendances_class_schedules",
                        column: x => x.class_id,
                        principalTable: "class_schedules",
                        principalColumn: "class_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attendances_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "feedbacks",
                columns: table => new
                {
                    feedback_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    member_id = table.Column<int>(type: "int", nullable: false),
                    trainer_id = table.Column<int>(type: "int", nullable: false),
                    message = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    submitted_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_feedbacks", x => x.feedback_id);
                    table.ForeignKey(
                        name: "FK_feedbacks_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_feedbacks_trainers",
                        column: x => x.trainer_id,
                        principalTable: "trainers",
                        principalColumn: "trainer_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "member_assessments",
                columns: table => new
                {
                    member_id = table.Column<int>(type: "int", nullable: false),
                    height_cm = table.Column<short>(type: "smallint", nullable: false),
                    weight_kg = table.Column<short>(type: "smallint", nullable: false),
                    activity_level = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    calorie_goal = table.Column<short>(type: "smallint", nullable: false),
                    updated_utc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    row_version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_assessments", x => x.member_id);
                    table.ForeignKey(
                        name: "FK_member_assessments_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "member_groups",
                columns: table => new
                {
                    member_id = table.Column<int>(type: "int", nullable: false),
                    plan_id = table.Column<int>(type: "int", nullable: false),
                    group_number = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_groups", x => new { x.member_id, x.plan_id });
                    table.ForeignKey(
                        name: "FK_member_groups_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_member_groups_membership_plans",
                        column: x => x.plan_id,
                        principalTable: "membership_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_transactions",
                columns: table => new
                {
                    transaction_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    member_id = table.Column<int>(type: "int", nullable: true),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    payment_method = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    remarks = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_transactions", x => x.transaction_id);
                    table.ForeignKey(
                        name: "FK_payment_transactions_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "plan_purchases",
                columns: table => new
                {
                    purchase_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    plan_id = table.Column<int>(type: "int", nullable: false),
                    member_id = table.Column<int>(type: "int", nullable: false),
                    transaction_id = table.Column<int>(type: "int", nullable: false),
                    expiration_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plan_purchases", x => x.purchase_id);
                    table.ForeignKey(
                        name: "FK_plan_purchases_members",
                        column: x => x.member_id,
                        principalTable: "members",
                        principalColumn: "member_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_plan_purchases_membership_plans",
                        column: x => x.plan_id,
                        principalTable: "membership_plans",
                        principalColumn: "plan_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_plan_purchases_payment_transactions",
                        column: x => x.transaction_id,
                        principalTable: "payment_transactions",
                        principalColumn: "transaction_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_accounts_email",
                table: "accounts",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_admins_email",
                table: "admins",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_admins_nic",
                table: "admins",
                column: "nic",
                unique: true,
                filter: "nic IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_attendances_class_id",
                table: "attendances",
                column: "class_id");

            migrationBuilder.CreateIndex(
                name: "IX_attendances_date_status",
                table: "attendances",
                columns: new[] { "attendance_date", "status" });

            migrationBuilder.CreateIndex(
                name: "UX_attendances_member_class_date",
                table: "attendances",
                columns: new[] { "member_id", "class_id", "attendance_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_class_schedules_date",
                table: "class_schedules",
                column: "class_date");

            migrationBuilder.CreateIndex(
                name: "IX_class_schedules_plan_group_date",
                table: "class_schedules",
                columns: new[] { "plan_id", "group_number", "class_date" });

            migrationBuilder.CreateIndex(
                name: "IX_class_schedules_trainer_date",
                table: "class_schedules",
                columns: new[] { "trainer_id", "class_date" });

            migrationBuilder.CreateIndex(
                name: "IX_feedbacks_member_id",
                table: "feedbacks",
                column: "member_id");

            migrationBuilder.CreateIndex(
                name: "IX_feedbacks_trainer_date",
                table: "feedbacks",
                columns: new[] { "trainer_id", "submitted_date" });

            migrationBuilder.CreateIndex(
                name: "IX_member_groups_plan_group",
                table: "member_groups",
                columns: new[] { "plan_id", "group_number" });

            migrationBuilder.CreateIndex(
                name: "IX_members_plan_id",
                table: "members",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "UX_members_email",
                table: "members",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_members_nic",
                table: "members",
                column: "nic",
                unique: true,
                filter: "nic IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_trainer_id",
                table: "membership_plans",
                column: "trainer_id");

            migrationBuilder.CreateIndex(
                name: "UX_membership_plans_plan_name",
                table: "membership_plans",
                column: "plan_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_date_status",
                table: "payment_transactions",
                columns: new[] { "transaction_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_member_date",
                table: "payment_transactions",
                columns: new[] { "member_id", "transaction_date", "transaction_id" });

            migrationBuilder.CreateIndex(
                name: "IX_plan_benefits_plan_id",
                table: "plan_benefits",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_plan_purchases_member_expiration",
                table: "plan_purchases",
                columns: new[] { "member_id", "expiration_date" });

            migrationBuilder.CreateIndex(
                name: "IX_plan_purchases_plan_id",
                table: "plan_purchases",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_plan_purchases_transaction_id",
                table: "plan_purchases",
                column: "transaction_id");

            migrationBuilder.CreateIndex(
                name: "UX_trainers_email",
                table: "trainers",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_trainers_nic",
                table: "trainers",
                column: "nic",
                unique: true,
                filter: "nic IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_account_id",
                table: "user_sessions",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "UX_user_sessions_token_hash",
                table: "user_sessions",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admins");

            migrationBuilder.DropTable(
                name: "attendances");

            migrationBuilder.DropTable(
                name: "feedbacks");

            migrationBuilder.DropTable(
                name: "member_assessments");

            migrationBuilder.DropTable(
                name: "member_groups");

            migrationBuilder.DropTable(
                name: "plan_benefits");

            migrationBuilder.DropTable(
                name: "plan_purchases");

            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropTable(
                name: "class_schedules");

            migrationBuilder.DropTable(
                name: "payment_transactions");

            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "members");

            migrationBuilder.DropTable(
                name: "membership_plans");

            migrationBuilder.DropTable(
                name: "trainers");
        }
    }
}
