using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleDocuments.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemplacerRappelEnvoye : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RappelEnvoye",
                table: "Documents");

            migrationBuilder.AddColumn<int>(
                name: "DernierRappel",
                table: "Documents",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DernierRappel",
                table: "Documents");

            migrationBuilder.AddColumn<bool>(
                name: "RappelEnvoye",
                table: "Documents",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }
    }
}
