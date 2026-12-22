using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReviewWeather.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRepositoryToSyncRun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "RepositoryId",
                table: "SyncRuns",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_SyncRuns_RepositoryId",
                table: "SyncRuns",
                column: "RepositoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_SyncRuns_Repositories_RepositoryId",
                table: "SyncRuns",
                column: "RepositoryId",
                principalTable: "Repositories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SyncRuns_Repositories_RepositoryId",
                table: "SyncRuns");

            migrationBuilder.DropIndex(
                name: "IX_SyncRuns_RepositoryId",
                table: "SyncRuns");

            migrationBuilder.DropColumn(
                name: "RepositoryId",
                table: "SyncRuns");
        }
    }
}
