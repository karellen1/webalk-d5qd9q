using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace MeetingNotesAPI.Identity;
public sealed class MeetingNotesAuthDbContext(DbContextOptions<MeetingNotesAuthDbContext> options)
    : IdentityDbContext<MeetingUser>(options)
{
    public DbSet<MeetingJob> MeetingJobs => Set<MeetingJob>();
    public DbSet<MeetingTag> MeetingTags => Set<MeetingTag>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<MeetingTag>().HasIndex(x => new { x.OwnerId, x.NormalizedName }).IsUnique();
        builder.Entity<MeetingJob>().HasIndex(x => x.OwnerId);
    }
}
