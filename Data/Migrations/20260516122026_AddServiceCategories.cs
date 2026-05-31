using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MedicalServices_Specialties_SpecialtyId",
                table: "MedicalServices");

            migrationBuilder.DropIndex(
                name: "IX_MedicalServices_SpecialtyId",
                table: "MedicalServices");

            migrationBuilder.CreateTable(
                name: "ServiceCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceCategories", x => x.Id);
                });

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "MedicalServices",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "ServiceCategoryId",
                table: "MedicalServices",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [MedicalServices])
                BEGIN
                    INSERT INTO [ServiceCategories] ([Name], [Description], [IsActive])
                    VALUES (N'Загальні послуги', N'Категорія для послуг, створених до оновлення структури сайту.', CAST(1 AS bit));

                    DECLARE @DefaultCategoryId int = SCOPE_IDENTITY();

                    UPDATE [MedicalServices]
                    SET [ServiceCategoryId] = @DefaultCategoryId
                    WHERE [ServiceCategoryId] IS NULL;
                END
                """);

            migrationBuilder.AlterColumn<int>(
                name: "ServiceCategoryId",
                table: "MedicalServices",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "SpecialtyId",
                table: "MedicalServices");

            migrationBuilder.CreateIndex(
                name: "IX_MedicalServices_ServiceCategoryId",
                table: "MedicalServices",
                column: "ServiceCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicalServices_ServiceCategories_ServiceCategoryId",
                table: "MedicalServices",
                column: "ServiceCategoryId",
                principalTable: "ServiceCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MedicalServices_ServiceCategories_ServiceCategoryId",
                table: "MedicalServices");

            migrationBuilder.DropTable(
                name: "ServiceCategories");

            migrationBuilder.DropIndex(
                name: "IX_MedicalServices_ServiceCategoryId",
                table: "MedicalServices");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "MedicalServices");

            migrationBuilder.DropColumn(
                name: "ServiceCategoryId",
                table: "MedicalServices");

            migrationBuilder.AddColumn<int>(
                name: "SpecialtyId",
                table: "MedicalServices",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MedicalServices_SpecialtyId",
                table: "MedicalServices",
                column: "SpecialtyId");

            migrationBuilder.AddForeignKey(
                name: "FK_MedicalServices_Specialties_SpecialtyId",
                table: "MedicalServices",
                column: "SpecialtyId",
                principalTable: "Specialties",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
