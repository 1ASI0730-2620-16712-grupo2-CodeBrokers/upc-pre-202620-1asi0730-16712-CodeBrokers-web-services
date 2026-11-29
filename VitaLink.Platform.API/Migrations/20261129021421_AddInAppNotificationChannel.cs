using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VitaLink.Platform.API.Migrations
{
    /// <inheritdoc />
    public partial class AddInAppNotificationChannel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_n_channel",
                schema: "notification",
                table: "notifications");

            migrationBuilder.AddCheckConstraint(
                name: "ck_n_channel",
                schema: "notification",
                table: "notifications",
                sql: "channel IN ('EMAIL','SMS','INAPP')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_n_channel",
                schema: "notification",
                table: "notifications");

            migrationBuilder.AddCheckConstraint(
                name: "ck_n_channel",
                schema: "notification",
                table: "notifications",
                sql: "channel IN ('EMAIL','SMS')");
        }
    }
}
