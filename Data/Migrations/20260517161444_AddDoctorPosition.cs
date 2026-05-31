using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorPosition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Position",
                table: "Doctors",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE d
                SET [Position] = COALESCE(c.[Name], N'Лікар')
                FROM [Doctors] d
                LEFT JOIN [ServiceCategories] c ON c.[Id] = d.[ServiceCategoryId]
                WHERE d.[Position] = N'';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Position",
                table: "Doctors");
        }
    }
}
