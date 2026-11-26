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
    public async Task<ActionResult<List<TagResponse>>> List(CancellationToken ct)
    {
        var ownerId = RequestClient.Get(HttpContext).OwnerId;
        return await db.MeetingTags.Where(tag => tag.OwnerId == ownerId)
            .OrderBy(tag => tag.NormalizedName)
            .Select(tag => new TagResponse(tag.Id, tag.Name)).ToListAsync(ct);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TagInput input, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 50)
            return BadRequest(new { error = "A címke neve 1–50 karakter lehet." });

        var tag = new MeetingTag { OwnerId = RequestClient.Get(HttpContext).OwnerId,
            Name = name, NormalizedName = name.Normalize().ToUpperInvariant() };
        db.MeetingTags.Add(tag);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return Conflict(new { error = "Ilyen nevű címkéd már van." });
        }
        return StatusCode(StatusCodes.Status201Created, new TagResponse(tag.Id, tag.Name));
    }
}
