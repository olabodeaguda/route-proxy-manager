using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RouterProxyManager.Data.Migrations
{
    /// <inheritdoc />
    public partial class RouteTransformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HealthCheckConfigs_Clusters_ClusterId1",
                table: "HealthCheckConfigs");

            migrationBuilder.DropIndex(
                name: "IX_HealthCheckConfigs_ClusterId1",
                table: "HealthCheckConfigs");

            migrationBuilder.DropColumn(
                name: "ClusterId1",
                table: "HealthCheckConfigs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ClusterId1",
                table: "HealthCheckConfigs",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HealthCheckConfigs_ClusterId1",
                table: "HealthCheckConfigs",
                column: "ClusterId1",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_HealthCheckConfigs_Clusters_ClusterId1",
                table: "HealthCheckConfigs",
                column: "ClusterId1",
                principalTable: "Clusters",
                principalColumn: "Id");
        }
    }
}
