using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace School_Management_System.Migrations
{
    /// <inheritdoc />
    public partial class SeedStudentsAndGrades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Grades",
                columns: new[] { "Id", "LetterGrade", "Score", "StudentId", "SubjectId" },
                values: new object[,]
                {
                    { 1, "B+", 88.5, 1, 1 },
                    { 2, "A", 91.5, 1, 1 }
                });

            migrationBuilder.InsertData(
                table: "Students",
                columns: new[] { "Id", "ClassId", "DateOfBirth", "ParentId", "StudentCode", "UserId" },
                values: new object[,]
                {
                    { 2, 1, new DateTime(2008, 1, 10, 0, 0, 0, 0, DateTimeKind.Unspecified), null, "STU-2026-002", 8 },
                    { 3, 1, new DateTime(2008, 4, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), null, "STU-2026-003", 9 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Grades",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Grades",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Students",
                keyColumn: "Id",
                keyValue: 3);
        }
    }
}
