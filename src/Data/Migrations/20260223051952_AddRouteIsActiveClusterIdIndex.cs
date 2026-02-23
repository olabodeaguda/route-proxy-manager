using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RouterProxyManager.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRouteIsActiveClusterIdIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Routes_IsActive_ClusterId",
                table: "Routes",
                columns: new[] { "IsActive", "ClusterId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Routes_IsActive_ClusterId",
                table: "Routes");
        }
    }
}
