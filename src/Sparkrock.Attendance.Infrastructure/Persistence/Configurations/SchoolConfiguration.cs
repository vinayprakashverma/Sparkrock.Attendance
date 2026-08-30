using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sparkrock.Attendance.Domain.Schools;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Configurations;

internal sealed class SchoolConfiguration : IEntityTypeConfiguration<School>
{
    public void Configure(EntityTypeBuilder<School> builder)
    {
        builder.ToTable("Schools");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.SchoolYearStartMonth).IsRequired();
        builder.Property(s => s.ChronicAbsenceDayThreshold).IsRequired();
        builder.Property(s => s.IsActive).IsRequired();

        builder.Ignore(s => s.ChronicAbsencePolicy);
    }
}
