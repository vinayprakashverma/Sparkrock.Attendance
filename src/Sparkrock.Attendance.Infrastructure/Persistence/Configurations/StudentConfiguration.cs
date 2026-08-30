using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sparkrock.Attendance.Domain.Schools;
using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.SchoolId).IsRequired();
        builder.Property(s => s.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.LastName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Grade).HasMaxLength(10);
        builder.Property(s => s.DateOfBirth);
        builder.Property(s => s.IsActive).IsRequired();

        builder.Ignore(s => s.DisplayName);

        builder.HasIndex(s => s.SchoolId);
        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(s => s.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
