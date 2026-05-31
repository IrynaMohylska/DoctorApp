using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoctorApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class BackfillUserNameParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE AspNetUsers
                SET
                    LastName = CASE
                        WHEN LTRIM(RTRIM(ISNULL(LastName, N''))) = N'' AND CHARINDEX(N' ', LTRIM(RTRIM(FullName))) > 0
                            THEN LEFT(LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) - 1)
                        WHEN LTRIM(RTRIM(ISNULL(LastName, N''))) = N''
                            THEN LTRIM(RTRIM(FullName))
                        ELSE LastName
                    END,
                    FirstName = CASE
                        WHEN LTRIM(RTRIM(ISNULL(FirstName, N''))) = N'' AND CHARINDEX(N' ', LTRIM(RTRIM(FullName))) > 0
                            THEN
                                CASE
                                    WHEN CHARINDEX(N' ', LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1) > 0
                                        THEN SUBSTRING(
                                            LTRIM(RTRIM(FullName)),
                                            CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1,
                                            CHARINDEX(N' ', LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1) - CHARINDEX(N' ', LTRIM(RTRIM(FullName))) - 1
                                        )
                                    ELSE SUBSTRING(LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1, 150)
                                END
                        WHEN LTRIM(RTRIM(ISNULL(FirstName, N''))) = N''
                            THEN COALESCE(Email, UserName, N'')
                        ELSE FirstName
                    END,
                    MiddleName = CASE
                        WHEN (MiddleName IS NULL OR LTRIM(RTRIM(MiddleName)) = N'')
                            AND CHARINDEX(N' ', LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1) > 0
                            THEN SUBSTRING(
                                LTRIM(RTRIM(FullName)),
                                CHARINDEX(N' ', LTRIM(RTRIM(FullName)), CHARINDEX(N' ', LTRIM(RTRIM(FullName))) + 1) + 1,
                                150
                            )
                        ELSE MiddleName
                    END
                WHERE LTRIM(RTRIM(ISNULL(FullName, N''))) <> N'';
                """);

            migrationBuilder.Sql("""
                UPDATE AspNetUsers
                SET FullName = LTRIM(RTRIM(CONCAT(LastName, N' ', FirstName, N' ', ISNULL(MiddleName, N''))))
                WHERE LTRIM(RTRIM(ISNULL(FullName, N''))) = N''
                  AND (LTRIM(RTRIM(ISNULL(LastName, N''))) <> N'' OR LTRIM(RTRIM(ISNULL(FirstName, N''))) <> N'');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
