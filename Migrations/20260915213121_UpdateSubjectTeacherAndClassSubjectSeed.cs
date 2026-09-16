using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace School_Management_System.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSubjectTeacherAndClassSubjectSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subjects_Teachers_TeacherId",
                table: "Subjects");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "Subjects",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Subjects",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Credits",
                table: "Subjects",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Subjects",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Capacity",
                table: "Classes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Classes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Room",
                table: "Classes",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClassSubject",
                columns: table => new
                {
                    ClassesId = table.Column<int>(type: "int", nullable: false),
                    SubjectsId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassSubject", x => new { x.ClassesId, x.SubjectsId });
                    table.ForeignKey(
                        name: "FK_ClassSubject_Classes_ClassesId",
                        column: x => x.ClassesId,
                        principalTable: "Classes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassSubject_Subjects_SubjectsId",
                        column: x => x.SubjectsId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ClassSubject",
                columns: new[] { "ClassesId", "SubjectsId" },
                values: new object[] { 1, 1 });

            migrationBuilder.UpdateData(
                table: "Classes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Capacity", "Description", "GradeLevel", "Name", "Room" },
                values: new object[] { 30, null, "Grade 10", "Grade 10 - A", "Room 201" });

            migrationBuilder.InsertData(
                table: "Classes",
                columns: new[] { "Id", "Capacity", "Description", "GradeLevel", "Name", "Room" },
                values: new object[,]
                {
                    { 2, 30, null, "Grade 11", "Grade 11 - B", "Room 305" },
                    { 3, 30, null, "Grade 12", "Grade 12 - A", "Room 210" },
                    { 4, 30, null, "Grade 9", "Grade 9 - C", "Room 102" }
                });

            migrationBuilder.UpdateData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Code", "Credits", "Description" },
                values: new object[] { "MATH-101", 4, "Algebra, geometry and introductory calculus." });

            migrationBuilder.InsertData(
                table: "Subjects",
                columns: new[] { "Id", "Code", "Credits", "Description", "Name", "TeacherId" },
                values: new object[,]
                {
                    { 2, "STAT-201", 3, "Probability, data analysis and interpretation.", "Statistics", 1 },
                    { 3, "PHYS-101", 4, "Mechanics, thermodynamics and waves.", "Physics", 2 },
                    { 4, "CHEM-201", 4, "Organic and inorganic chemistry fundamentals.", "Chemistry", 2 },
                    { 5, "ENG-101", 3, "Classic and modern literary analysis.", "English Literature", null },
                    { 6, "ENG-201", 2, "Narrative technique and composition.", "Creative Writing", null },
                    { 7, "HIS-101", 3, "World history from antiquity to the modern era.", "History", null },
                    { 8, "BIO-101", 4, "Cell biology, genetics and ecology.", "Biology", null },
                    { 9, "GEO-101", 2, "Physical and human geography.", "Geography", null }
                });

            migrationBuilder.InsertData(
                table: "Timetables",
                columns: new[] { "Id", "ClassId", "DayOfWeek", "EndTime", "RoomNumber", "StartTime", "SubjectId" },
                values: new object[] { 1, 1, "Sunday", new TimeSpan(0, 9, 30, 0, 0), "201", new TimeSpan(0, 8, 0, 0, 0), 1 });

            migrationBuilder.InsertData(
                table: "ClassSubject",
                columns: new[] { "ClassesId", "SubjectsId" },
                values: new object[,]
                {
                    { 1, 3 },
                    { 1, 5 },
                    { 1, 7 },
                    { 2, 2 },
                    { 2, 4 },
                    { 2, 5 },
                    { 2, 8 },
                    { 3, 2 },
                    { 3, 4 },
                    { 3, 6 },
                    { 4, 1 },
                    { 4, 3 },
                    { 4, 7 },
                    { 4, 8 }
                });

            migrationBuilder.InsertData(
                table: "Timetables",
                columns: new[] { "Id", "ClassId", "DayOfWeek", "EndTime", "RoomNumber", "StartTime", "SubjectId" },
                values: new object[,]
                {
                    { 2, 1, "Monday", new TimeSpan(0, 9, 30, 0, 0), "201", new TimeSpan(0, 8, 0, 0, 0), 3 },
                    { 3, 1, "Tuesday", new TimeSpan(0, 11, 30, 0, 0), "204", new TimeSpan(0, 10, 0, 0, 0), 5 },
                    { 4, 1, "Wednesday", new TimeSpan(0, 11, 30, 0, 0), "207", new TimeSpan(0, 10, 0, 0, 0), 7 },
                    { 5, 2, "Monday", new TimeSpan(0, 13, 30, 0, 0), "305", new TimeSpan(0, 12, 0, 0, 0), 2 },
                    { 6, 2, "Tuesday", new TimeSpan(0, 13, 30, 0, 0), "Lab 2", new TimeSpan(0, 12, 0, 0, 0), 8 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSubject_SubjectsId",
                table: "ClassSubject",
                column: "SubjectsId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subjects_Teachers_TeacherId",
                table: "Subjects",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subjects_Teachers_TeacherId",
                table: "Subjects");

            migrationBuilder.DropTable(
                name: "ClassSubject");

            migrationBuilder.DeleteData(
                table: "Classes",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Classes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Timetables",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Classes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Subjects",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "Credits",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "Capacity",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Classes");

            migrationBuilder.DropColumn(
                name: "Room",
                table: "Classes");

            migrationBuilder.AlterColumn<int>(
                name: "TeacherId",
                table: "Subjects",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.UpdateData(
                table: "Classes",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "GradeLevel", "Name" },
                values: new object[] { "10th Grade", "10-A" });

            migrationBuilder.AddForeignKey(
                name: "FK_Subjects_Teachers_TeacherId",
                table: "Subjects",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
