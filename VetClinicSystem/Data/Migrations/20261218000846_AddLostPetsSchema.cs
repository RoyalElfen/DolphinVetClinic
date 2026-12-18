using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetClinicSystem.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLostPetsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LostPets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SpeciesAndBreed = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    AgeText = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    LastSeenLocation = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    DescriptionOrContact = table.Column<string>(type: "TEXT", maxLength: 1500, nullable: false),
                    PhotoPath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LostPets", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LostPets");
        }
    }
}
