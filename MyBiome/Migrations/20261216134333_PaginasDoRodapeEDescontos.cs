using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyBiome.Migrations
{
    public partial class PaginasDoRodapeEDescontos : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "Orders",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "DiscountCode",
                table: "Orders",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContactMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Handled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DiscountCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Percent = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    IssuedToEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaxUses = table.Column<int>(type: "int", nullable: false),
                    TimesUsed = table.Column<int>(type: "int", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscountCodes", x => x.Id);
                });

            // A tabela Subscribers ja existe na base de producao, criada por
            // uma migracao antiga cujo codigo se perdeu do repositorio, e tem
            // inscritos la dentro. O modelo so agora foi escrito, por isso o
            // EF quer cria-la. Criar so se faltar: numa base nova nasce aqui,
            // numa base antiga fica como esta, com a gente que ja la tem.
            migrationBuilder.Sql(@"
                IF OBJECT_ID(N'[Subscribers]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [Subscribers] (
                        [Id] int NOT NULL IDENTITY(1,1),
                        [Email] nvarchar(256) NOT NULL,
                        [SubscribedAt] datetime2 NOT NULL,
                        [IsActive] bit NOT NULL,
                        CONSTRAINT [PK_Subscribers] PRIMARY KEY ([Id])
                    );
                END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContactMessages");

            migrationBuilder.DropTable(
                name: "DiscountCodes");

            // A tabela Subscribers nao se apaga aqui: pode ser anterior a
            // esta migracao e levar inscritos a frente.

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DiscountCode",
                table: "Orders");
        }
    }
}
