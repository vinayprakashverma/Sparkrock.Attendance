using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Infrastructure.Persistence.ReferenceData;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Configurations;

internal sealed class AttendanceCodeConfiguration : IEntityTypeConfiguration<AttendanceCode>
{
    public void Configure(EntityTypeBuilder<AttendanceCode> builder)
    {
        builder.ToTable("AttendanceCodes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Code).IsRequired().HasMaxLength(AttendanceCode.MaxCodeLength);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(100);
        builder.Property(c => c.IsAbsence).IsRequired();
        builder.Property(c => c.IsExcused).IsRequired();
        builder.Property(c => c.IsActive).IsRequired();

        builder.Ignore(c => c.Classification);

        builder.HasIndex(c => c.Code).IsUnique();

        builder.HasData(AttendanceCodeSeed.All.Select(d => new
        {
            d.Id,
            d.Code,
            d.Description,
            d.IsAbsence,
            d.IsExcused,
            IsActive = true,
        }));
    }
}
