using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceDoctorSpecialtyWithServiceCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specialties_SpecialtyId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_SpecialtyId",
                table: "Doctors");

            migrationBuilder.AddColumn<int>(
                name: "ServiceCategoryId",
                table: "Doctors",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO [ServiceCategories] ([Name], [Description], [IsActive])
                SELECT s.[Name], s.[Description], CAST(1 AS bit)
                FROM [Specialties] s
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [ServiceCategories] c
                    WHERE c.[Name] = s.[Name]
                );

                UPDATE d
                SET [ServiceCategoryId] = c.[Id]
                FROM [Doctors] d
                INNER JOIN [Specialties] s ON s.[Id] = d.[SpecialtyId]
                INNER JOIN [ServiceCategories] c ON c.[Name] = s.[Name];

                IF EXISTS (SELECT 1 FROM [Doctors] WHERE [ServiceCategoryId] IS NULL)
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM [ServiceCategories] WHERE [Name] = N'Загальний напрям')
                    BEGIN
                        INSERT INTO [ServiceCategories] ([Name], [Description], [IsActive])
                        VALUES (N'Загальний напрям', N'Напрям для лікарів без вказаної категорії.', CAST(1 AS bit));
                    END

                    UPDATE [Doctors]
                    SET [ServiceCategoryId] = (SELECT TOP 1 [Id] FROM [ServiceCategories] WHERE [Name] = N'Загальний напрям')
                    WHERE [ServiceCategoryId] IS NULL;
                END
                """);

            migrationBuilder.DropColumn(
                name: "SpecialtyId",
                table: "Doctors");

            migrationBuilder.AlterColumn<int>(
                name: "ServiceCategoryId",
                table: "Doctors",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropTable(
                name: "Specialties");

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_ServiceCategoryId",
                table: "Doctors",
                column: "ServiceCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_ServiceCategories_ServiceCategoryId",
                table: "Doctors",
                column: "ServiceCategoryId",
                principalTable: "ServiceCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_ServiceCategories_ServiceCategoryId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_ServiceCategoryId",
                table: "Doctors");

            migrationBuilder.CreateTable(
                name: "Specialties",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Specialties", x => x.Id);
                });

            migrationBuilder.Sql("""
                INSERT INTO [Specialties] ([Name], [Description])
                SELECT c.[Name], c.[Description]
                FROM [ServiceCategories] c
                WHERE EXISTS (
                    SELECT 1
                    FROM [Doctors] d
                    WHERE d.[ServiceCategoryId] = c.[Id]
                );
                """);

            migrationBuilder.AddColumn<int>(
                name: "SpecialtyId",
                table: "Doctors",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE d
                SET [SpecialtyId] = s.[Id]
                FROM [Doctors] d
                INNER JOIN [ServiceCategories] c ON c.[Id] = d.[ServiceCategoryId]
                INNER JOIN [Specialties] s ON s.[Name] = c.[Name];
                """);

            migrationBuilder.DropColumn(
                name: "ServiceCategoryId",
                table: "Doctors");

            migrationBuilder.AlterColumn<int>(
                name: "SpecialtyId",
                table: "Doctors",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_SpecialtyId",
                table: "Doctors",
                column: "SpecialtyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specialties_SpecialtyId",
                table: "Doctors",
                column: "SpecialtyId",
                principalTable: "Specialties",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
