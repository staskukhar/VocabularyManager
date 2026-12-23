using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VocabularyManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMeaningImageColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "Image",
                table: "Meanings",
                type: "bytea",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Image",
                table: "Meanings");
        }
    }
}
