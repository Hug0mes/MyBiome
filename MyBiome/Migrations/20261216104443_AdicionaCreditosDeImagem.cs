using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyBiome.Migrations
{
    public partial class AdicionaCreditosDeImagem : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Image1Credit",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image2Credit",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Image3Credit",
                table: "Products",
                type: "nvarchar(max)",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Image1Credit",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Image2Credit",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Image3Credit",
                table: "Products");
        }
    }
}
