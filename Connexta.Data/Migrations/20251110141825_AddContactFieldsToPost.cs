using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Connexta.Migrations
{
    /// <inheritdoc />
    public partial class AddContactFieldsToPost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Posts",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "Posts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Posts");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "Posts");
        }
    }
}
