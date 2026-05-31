using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "PatientId",
                table: "Appointments",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<string>(
                name: "GuestEmail",
                table: "Appointments",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestFirstName",
                table: "Appointments",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestLastName",
                table: "Appointments",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestMiddleName",
                table: "Appointments",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestPhoneNumber",
                table: "Appointments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [Appointments]
                SET [Status] = N'Заплановано'
                WHERE [Status] = N'Р—Р°РїР»Р°РЅРѕРІР°РЅРѕ';

                UPDATE [Appointments]
                SET [Status] = N'Скасовано'
                WHERE [Status] = N'РЎРєР°СЃРѕРІР°РЅРѕ';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GuestEmail",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "GuestFirstName",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "GuestLastName",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "GuestMiddleName",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "GuestPhoneNumber",
                table: "Appointments");

            migrationBuilder.AlterColumn<string>(
                name: "PatientId",
                table: "Appointments",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);
        }
    }
}
