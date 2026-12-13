using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mesh247.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckInSubmissionDateLocal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "SubmissionDateLocal",
                table: "CheckIns",
                type: "date",
                nullable: true);

            // Backfill SubmissionDateLocal (Egypt local date) for the latest existing Check-in per (UserId, local date).
            // Any pre-existing historical duplicates on the same date remain NULL so the filtered unique index succeeds safely.
            migrationBuilder.Sql(
                """
                WITH RankedCheckIns AS (
                    SELECT
                        Id,
                        CAST((SubmittedAtUtc AT TIME ZONE 'UTC') AT TIME ZONE 'Egypt Standard Time' AS date) AS LocalDate,
                        ROW_NUMBER() OVER (
                            PARTITION BY UserId, CAST((SubmittedAtUtc AT TIME ZONE 'UTC') AT TIME ZONE 'Egypt Standard Time' AS date)
                            ORDER BY SubmittedAtUtc DESC, Id DESC
                        ) AS RowNum
                    FROM CheckIns
                )
                UPDATE c
                SET c.SubmissionDateLocal = r.LocalDate
                FROM CheckIns c
                INNER JOIN RankedCheckIns r ON c.Id = r.Id
                WHERE r.RowNum = 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CheckIns_UserId_SubmissionDateLocal",
                table: "CheckIns",
                columns: new[] { "UserId", "SubmissionDateLocal" },
                unique: true,
                filter: "[SubmissionDateLocal] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CheckIns_UserId_SubmissionDateLocal",
                table: "CheckIns");

            migrationBuilder.DropColumn(
                name: "SubmissionDateLocal",
                table: "CheckIns");
        }
    }
}
