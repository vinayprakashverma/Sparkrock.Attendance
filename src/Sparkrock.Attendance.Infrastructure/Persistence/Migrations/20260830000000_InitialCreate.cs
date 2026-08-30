using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sparkrock.Attendance.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AttendanceCodes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                Description = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                IsAbsence = table.Column<bool>(type: "bit", nullable: false),
                IsExcused = table.Column<bool>(type: "bit", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
            },
            constraints: table => table.PrimaryKey("PK_AttendanceCodes", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Schools",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                SchoolYearStartMonth = table.Column<int>(type: "int", nullable: false),
                ChronicAbsenceDayThreshold = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
            },
            constraints: table => table.PrimaryKey("PK_Schools", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Students",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SchoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Grade = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Students", x => x.Id);
                table.ForeignKey(
                    name: "FK_Students_Schools_SchoolId",
                    column: x => x.SchoolId,
                    principalTable: "Schools",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StudentAttendance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SchoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                AttendanceCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CodeValue = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                IsAbsence = table.Column<bool>(type: "bit", nullable: false),
                IsExcused = table.Column<bool>(type: "bit", nullable: false),
                MinutesLate = table.Column<int>(type: "int", nullable: false),
                Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RecordedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                LastModifiedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                LastModifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ConcurrencyToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StudentAttendance", x => x.Id);
                table.ForeignKey(
                    name: "FK_StudentAttendance_AttendanceCodes_AttendanceCodeId",
                    column: x => x.AttendanceCodeId,
                    principalTable: "AttendanceCodes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentAttendance_Schools_SchoolId",
                    column: x => x.SchoolId,
                    principalTable: "Schools",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StudentAttendance_Students_StudentId",
                    column: x => x.StudentId,
                    principalTable: "Students",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "AttendanceCodes",
            columns: ["Id", "Code", "Description", "IsAbsence", "IsExcused", "IsActive"],
            values: new object[,]
            {
                { new Guid("a0000000-0000-0000-0000-000000000001"), "P", "Present", false, false, true },
                { new Guid("a0000000-0000-0000-0000-000000000002"), "A", "Absent - unexcused", true, false, true },
                { new Guid("a0000000-0000-0000-0000-000000000003"), "E", "Absent - excused", true, true, true },
                { new Guid("a0000000-0000-0000-0000-000000000004"), "T", "Tardy", false, false, true },
                { new Guid("a0000000-0000-0000-0000-000000000005"), "ISS", "In-school suspension", false, false, true },
                { new Guid("a0000000-0000-0000-0000-000000000006"), "OSS", "Out-of-school suspension", true, false, true },
            });

        migrationBuilder.CreateIndex(
            name: "IX_AttendanceCodes_Code",
            table: "AttendanceCodes",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Students_SchoolId",
            table: "Students",
            column: "SchoolId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentAttendance_AttendanceCodeId",
            table: "StudentAttendance",
            column: "AttendanceCodeId");

        migrationBuilder.CreateIndex(
            name: "IX_StudentAttendance_SchoolId_Date",
            table: "StudentAttendance",
            columns: ["SchoolId", "Date"]);

        migrationBuilder.CreateIndex(
            name: "IX_StudentAttendance_StudentId_Date",
            table: "StudentAttendance",
            columns: ["StudentId", "Date"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StudentAttendance");
        migrationBuilder.DropTable(name: "AttendanceCodes");
        migrationBuilder.DropTable(name: "Students");
        migrationBuilder.DropTable(name: "Schools");
    }
}
