using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mesh247.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCoreApplicationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CheckIns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MentalFatigueScore = table.Column<double>(type: "float", nullable: false),
                    ResourceAllocation = table.Column<int>(type: "int", nullable: false),
                    ProcessingStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LastProcessingAttemptAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProcessingCompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckIns", x => x.Id);
                    table.CheckConstraint("CK_CheckIns_AttemptCount", "[AttemptCount] >= 0");
                    table.CheckConstraint("CK_CheckIns_MentalFatigueScore", "[MentalFatigueScore] >= 0 AND [MentalFatigueScore] <= 10");
                    table.CheckConstraint("CK_CheckIns_ResourceAllocation", "[ResourceAllocation] >= 1 AND [ResourceAllocation] <= 10");
                    table.ForeignKey(
                        name: "FK_CheckIns_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<int>(type: "int", nullable: false),
                    WorkHoursPerDay = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WfhSetupAvailable = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkProfiles", x => x.Id);
                    table.CheckConstraint("CK_WorkProfiles_Designation", "[Designation] >= 0 AND [Designation] <= 5");
                    table.ForeignKey(
                        name: "FK_WorkProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CheckInProfileSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Gender = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompanyType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<int>(type: "int", nullable: false),
                    WorkHoursPerDay = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    WfhSetupAvailable = table.Column<bool>(type: "bit", nullable: false),
                    CapturedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CheckInProfileSnapshots", x => x.Id);
                    table.CheckConstraint("CK_CheckInProfileSnapshots_Designation", "[Designation] >= 0 AND [Designation] <= 5");
                    table.ForeignKey(
                        name: "FK_CheckInProfileSnapshots_CheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "CheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PredictionAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    HttpStatusCode = table.Column<int>(type: "int", nullable: true),
                    ErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModelName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModelVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PredictionAttempts", x => x.Id);
                    table.CheckConstraint("CK_PredictionAttempts_AttemptNumber", "[AttemptNumber] >= 1");
                    table.ForeignKey(
                        name: "FK_PredictionAttempts_CheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "CheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CheckInId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BurnRateScore = table.Column<double>(type: "float", nullable: false),
                    RiskLevel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModelName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ExplanationStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ModelNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImputedFeatures = table.Column<string>(type: "nvarchar(max)", nullable: false, defaultValue: "[]"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Predictions_CheckIns_CheckInId",
                        column: x => x.CheckInId,
                        principalTable: "CheckIns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PredictionExplanations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PredictionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeatureName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShapValue = table.Column<double>(type: "float", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PredictionExplanations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PredictionExplanations_Predictions_PredictionId",
                        column: x => x.PredictionId,
                        principalTable: "Predictions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CheckInProfileSnapshots_CheckInId",
                table: "CheckInProfileSnapshots",
                column: "CheckInId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CheckIns_ProcessingStatus_SubmittedAtUtc",
                table: "CheckIns",
                columns: new[] { "ProcessingStatus", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CheckIns_UserId_SubmittedAtUtc",
                table: "CheckIns",
                columns: new[] { "UserId", "SubmittedAtUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PredictionAttempts_CheckInId_AttemptNumber",
                table: "PredictionAttempts",
                columns: new[] { "CheckInId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PredictionExplanations_PredictionId_DisplayOrder",
                table: "PredictionExplanations",
                columns: new[] { "PredictionId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_CheckInId",
                table: "Predictions",
                column: "CheckInId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkProfiles_UserId",
                table: "WorkProfiles",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CheckInProfileSnapshots");

            migrationBuilder.DropTable(
                name: "PredictionAttempts");

            migrationBuilder.DropTable(
                name: "PredictionExplanations");

            migrationBuilder.DropTable(
                name: "WorkProfiles");

            migrationBuilder.DropTable(
                name: "Predictions");

            migrationBuilder.DropTable(
                name: "CheckIns");
        }
    }
}
