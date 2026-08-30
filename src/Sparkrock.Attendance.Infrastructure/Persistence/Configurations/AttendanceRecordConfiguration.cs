using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.Schools;
using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Configurations;

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("StudentAttendance");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.StudentId).IsRequired();
        builder.Property(r => r.SchoolId).IsRequired();
        builder.Property(r => r.Date).IsRequired();
        builder.Property(r => r.AttendanceCodeId).IsRequired();
        builder.Property(r => r.CodeValue).IsRequired().HasMaxLength(AttendanceCode.MaxCodeLength);
        builder.Property(r => r.IsAbsence).IsRequired();
        builder.Property(r => r.IsExcused).IsRequired();
        builder.Property(r => r.MinutesLate).IsRequired();
        builder.Property(r => r.Note).HasMaxLength(AttendanceRecord.MaxNoteLength);

        builder.Property(r => r.RecordedBy).IsRequired().HasMaxLength(256);
        builder.Property(r => r.RecordedAtUtc).IsRequired();
        builder.Property(r => r.LastModifiedBy).HasMaxLength(256);
        builder.Property(r => r.LastModifiedAtUtc);

        builder.Property(r => r.ConcurrencyToken).IsConcurrencyToken();

        builder.Ignore(r => r.Classification);

        // One authoritative record per student per day — the constraint the legacy schema lacked.
        builder.HasIndex(r => new { r.StudentId, r.Date }).IsUnique();

        // Supports history range scans and the chronic-absence tally for a school.
        builder.HasIndex(r => new { r.SchoolId, r.Date });

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(r => r.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<AttendanceCode>()
            .WithMany()
            .HasForeignKey(r => r.AttendanceCodeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
