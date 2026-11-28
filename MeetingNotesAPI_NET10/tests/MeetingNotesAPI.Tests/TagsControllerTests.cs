using MeetingNotesAPI.Controllers;
using MeetingNotesAPI.Identity;
using MeetingNotesAPI.Infrastructure;
using MeetingNotesAPI.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MeetingNotesAPI.Tests;

public sealed class TagsControllerTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("meetingnotes-tags-");
    private readonly DbContextOptions<MeetingNotesAuthDbContext> options;

    public TagsControllerTests()
    {
        var file = Path.Combine(directory.FullName, "tags.sqlite");
        options = new DbContextOptionsBuilder<MeetingNotesAuthDbContext>()
            .UseSqlite($"Data Source={file};Pooling=False").Options;
        using var db = new MeetingNotesAuthDbContext(options);
        db.Database.EnsureCreated();
    }

    [Fact]
    public async Task Create_PreservesTagAfterReopeningDatabase()
    {
        int id;
        using (var db = new MeetingNotesAuthDbContext(options))
        {
            id = await CreateProjectTag(db);
        }

        using var reopened = new MeetingNotesAuthDbContext(options);
        var tag = await reopened.MeetingTags.SingleAsync();
        Assert.Equal(id, tag.Id);
        Assert.Equal("projekt", tag.Name);
        Assert.Equal("anna", tag.OwnerId);
    }

    [Fact]
    public async Task Assign_SameTagTwice_CreatesOneAssignment()
    {
        using var db = new MeetingNotesAuthDbContext(options);
        db.MeetingJobs.Add(new MeetingJob { Id = "meeting", OwnerId = "anna", Title = "Projektindító" });
        await db.SaveChangesAsync();
        var id = await CreateProjectTag(db);
        var owner = Controller(db, "anna");

        Assert.IsType<NoContentResult>(await owner.Assign("meeting", id, default));
        Assert.IsType<NoContentResult>(await owner.Assign("meeting", id, default));

        var assignment = await db.MeetingTagAssignments.SingleAsync();
        Assert.Equal("meeting", assignment.MeetingId);
        Assert.Equal(id, assignment.TagId);
    }

    [Fact]
    public async Task Rename_AnotherUsersTag_ReturnsNotFoundAndPreservesName()
    {
        using var db = new MeetingNotesAuthDbContext(options);
        var id = await CreateProjectTag(db);

        var result = await Controller(db, "bela").Rename(id, new("más név"), default);

        Assert.IsType<NotFoundObjectResult>(result);
        var saved = await db.MeetingTags.AsNoTracking().SingleAsync(t => t.Id == id);
        Assert.Equal("projekt", saved.Name);
    }

    private static async Task<int> CreateProjectTag(MeetingNotesAuthDbContext db)
    {
        var result = await Controller(db, "anna").Create(new("projekt"), default);
        var created = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        return Assert.IsType<TagsController.TagResponse>(created.Value).Id;
    }

    private static TagsController Controller(MeetingNotesAuthDbContext db, string ownerId)
    {
        var context = new DefaultHttpContext();
        context.Items[ClientKeyMiddleware.ContextName] = new ClientOptions { OwnerId = ownerId };
        return new TagsController(db) { ControllerContext = new ControllerContext { HttpContext = context } };
    }

    public void Dispose() => directory.Delete(recursive: true);
}
