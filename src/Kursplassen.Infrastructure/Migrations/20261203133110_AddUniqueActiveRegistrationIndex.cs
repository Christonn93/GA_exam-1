using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kursplassen.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueActiveRegistrationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_registrations_CourseId",
                table: "registrations");

            migrationBuilder.CreateIndex(
                name: "IX_registrations_CourseId_ActiveParticipantUserId",
                table: "registrations",
                columns: new[] { "CourseId", "ActiveParticipantUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_registrations_CourseId_ActiveParticipantUserId",
                table: "registrations");

            migrationBuilder.CreateIndex(
                name: "IX_registrations_CourseId",
                table: "registrations",
                column: "CourseId");
        }
    }
}
