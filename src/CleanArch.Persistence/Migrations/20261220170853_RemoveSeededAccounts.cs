using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CleanArch.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeededAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "UserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a01", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" });

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "UserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a02", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" });

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "UserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a03", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" });

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "UserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a04", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" });

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "UserRoles",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a04", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02" });

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "User",
                keyColumn: "Id",
                keyValue: "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01");

            migrationBuilder.DeleteData(
                schema: "Identity",
                table: "User",
                keyColumn: "Id",
                keyValue: "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "Identity",
                table: "User",
                columns: new[] { "Id", "AccessFailedCount", "ConcurrencyStamp", "Email", "EmailConfirmed", "FirstName", "LastName", "LockoutEnabled", "LockoutEnd", "NormalizedEmail", "NormalizedUserName", "PasswordHash", "PhoneNumber", "PhoneNumberConfirmed", "SecurityStamp", "TwoFactorEnabled", "UserName" },
                values: new object[,]
                {
                    { "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01", 0, "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01", "superadmin@gmail.com", true, "Amit", "Naik", false, null, "SUPERADMIN@GMAIL.COM", "SUPERADMIN", "AQAAAAEAACcQAAAAEBLjouNqaeiVWbN0TbXUS3+ChW3d7aQIk/BQEkWBxlrdRRngp14b0BIH0Rp65qD6mA==", null, true, "B7E5C3A1D9F24E6A8C0B1D3F5E7A9C2B", false, "superadmin" },
                    { "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02", 0, "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02", "basicuser@gmail.com", true, "Basic", "User", false, null, "BASICUSER@GMAIL.COM", "BASICUSER", "AQAAAAEAACcQAAAAEBLjouNqaeiVWbN0TbXUS3+ChW3d7aQIk/BQEkWBxlrdRRngp14b0BIH0Rp65qD6mA==", null, true, "C8F6D4B2EA035F7B9D1C2E4A6F8B0D3C", false, "basicuser" }
                });

            migrationBuilder.InsertData(
                schema: "Identity",
                table: "UserRoles",
                columns: new[] { "RoleId", "UserId" },
                values: new object[,]
                {
                    { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a01", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" },
                    { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a02", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" },
                    { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a03", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" },
                    { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a04", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01" },
                    { "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a04", "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02" }
                });
        }
    }
}
