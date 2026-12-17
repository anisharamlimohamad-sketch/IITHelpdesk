using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpdesk.Migrations
{
    /// <inheritdoc />
    public partial class AddMisRequestDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            string[] columns =
            {
                "Company", "ContactNo", "DynamicDetailsJson",
                "FullName", "PcName", "Position", "SelectedSectionsJson"
            };

            foreach (string column in columns)
            {
                migrationBuilder.Sql($@"
IF NOT EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'[dbo].[MisRequests]')
      AND name = N'{column}')
BEGIN
    ALTER TABLE [dbo].[MisRequests]
    ADD [{column}] nvarchar(max) NOT NULL DEFAULT(N'');
END;");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Company",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "ContactNo",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "DynamicDetailsJson",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "FullName",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "PcName",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "MisRequests");

            migrationBuilder.DropColumn(
                name: "SelectedSectionsJson",
                table: "MisRequests");
        }
    }
}
