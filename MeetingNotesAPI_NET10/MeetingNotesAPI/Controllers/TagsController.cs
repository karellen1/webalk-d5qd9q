using MeetingNotesAPI.Identity;
using MeetingNotesAPI.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingNotesAPI.Controllers;

[ApiController]
[Route("api/tags")]
public sealed class TagsController(MeetingNotesAuthDbContext db) : ControllerBase
{
    public sealed record TagInput(string? Name);
    public sealed record TagResponse(int Id, string Name);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var ownerId = RequestClient.Get(HttpContext).OwnerId;
        var tags = await db.MeetingTags.Where(tag => tag.OwnerId == ownerId)
            .OrderBy(tag => tag.NormalizedName)
            .Select(tag => new { tag.Id, tag.Name, MeetingIds = db.MeetingTagAssignments
                .Where(link => link.TagId == tag.Id).Select(link => link.MeetingId).ToList() })
            .ToListAsync(ct);
        return Ok(tags);
    }

    [HttpPut("/api/meetings/{meetingId}/tags/{tagId:int}")]
    public async Task<IActionResult> Assign(string meetingId, int tagId, CancellationToken ct)
    {
        // A middleware ellenőrzi a megbeszélés tulajdonosát. A címke is saját kell legyen.
        var ownerId = RequestClient.Get(HttpContext).OwnerId;
        if (!await db.MeetingTags.AnyAsync(tag => tag.Id == tagId && tag.OwnerId == ownerId, ct))
            return NotFound(new { error = "Nincs ilyen saját címke." });

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO MeetingTagAssignments (MeetingId, TagId)
            SELECT Id, {tagId} FROM MeetingJobs WHERE Id = {meetingId} AND OwnerId = {ownerId}
            ON CONFLICT (MeetingId, TagId) DO NOTHING
            """, ct);
        return NoContent();
    }

    [HttpDelete("/api/meetings/{meetingId}/tags/{tagId:int}")]
    public async Task<IActionResult> Unassign(string meetingId, int tagId, CancellationToken ct)
    {
        var ownerId = RequestClient.Get(HttpContext).OwnerId;
        if (!await db.MeetingTags.AnyAsync(tag => tag.Id == tagId && tag.OwnerId == ownerId, ct))
            return NotFound(new { error = "Nincs ilyen saját címke." });

        await db.MeetingTagAssignments.Where(link => link.MeetingId == meetingId && link.TagId == tagId)
            .ExecuteDeleteAsync(ct);
        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> Create(TagInput input, CancellationToken ct)
    {
        var tag = new MeetingTag { OwnerId = RequestClient.Get(HttpContext).OwnerId,
            Name = string.Empty, NormalizedName = string.Empty };
        db.MeetingTags.Add(tag);
        return await SaveName(tag, input, ct);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, TagInput input, CancellationToken ct)
    {
        var ownerId = RequestClient.Get(HttpContext).OwnerId;
        var tag = await db.MeetingTags.SingleOrDefaultAsync(t => t.Id == id && t.OwnerId == ownerId, ct);
        if (tag is null)
            return NotFound(new { error = "Nincs ilyen saját címke." });

        return await SaveName(tag, input, ct);
    }

    private async Task<IActionResult> SaveName(MeetingTag tag, TagInput input, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 50)
            return BadRequest(new { error = "A címke neve 1–50 karakter lehet." });

        tag.Name = name;
        tag.NormalizedName = name.Normalize().ToUpperInvariant();
        var creating = db.Entry(tag).State == EntityState.Added;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Conflict(new { error = "Ilyen nevű címkéd már van." });
        }
        var response = new TagResponse(tag.Id, tag.Name);
        return creating ? StatusCode(StatusCodes.Status201Created, response) : Ok(response);
    }
}
