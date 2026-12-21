using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpdesk.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLocationAndRenameUserCategoryToArea : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UserCategory",
                table: "Incidents");

            migrationBuilder.UpdateData(
                table: "Incidents",
                keyColumn: "Id",
                keyValue: "1",
                column: "Area",
                value: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserCategory",
                table: "Incidents",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Incidents",
                keyColumn: "Id",
                keyValue: "1",
                columns: new[] { "UserCategory", "Area" },
                values: new object[] { "", "Common Office Level 2" });
        }
    }
}
