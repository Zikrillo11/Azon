using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Azon.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationClaimFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                table: "NotificationLogs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ClaimedAtUtc",
                table: "NotificationLogs",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Attempts",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "ClaimedAtUtc",
                table: "NotificationLogs");
        }
    }
}
