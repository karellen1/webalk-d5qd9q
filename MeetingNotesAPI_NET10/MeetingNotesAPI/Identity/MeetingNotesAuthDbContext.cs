using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace MeetingNotesAPI.Identity;
public sealed class MeetingNotesAuthDbContext(DbContextOptions<MeetingNotesAuthDbContext> options)
    : IdentityDbContext<MeetingUser>(options)
{
    public DbSet<MeetingJob> MeetingJobs => Set<MeetingJob>();
    public DbSet<MeetingTag> MeetingTags => Set<MeetingTag>();

    public DbSet<MeetingTagAssignment> MeetingTagAssignments => Set<MeetingTagAssignment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        var assignments = builder.Entity<MeetingTagAssignment>();
        assignments.HasKey(x => new { x.MeetingId, x.TagId });
        assignments.HasOne<MeetingJob>().WithMany().HasForeignKey(x => x.MeetingId);
        assignments.HasOne<MeetingTag>().WithMany().HasForeignKey(x => x.TagId);
        builder.Entity<MeetingTag>().HasIndex(x => new { x.OwnerId, x.NormalizedName }).IsUnique();
        builder.Entity<MeetingJob>().HasIndex(x => x.OwnerId);
    }
}
