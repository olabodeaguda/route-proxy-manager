using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnnexRouterProvider.Data.Migrations
{
    /// <inheritdoc />
    public partial class TransformRouter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Transforms",
                table: "Routes",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Transforms",
                table: "Routes");
        }
    }
}
