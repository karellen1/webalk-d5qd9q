namespace MeetingNotesAPI.Identity;

public sealed class MeetingTag
{
    public int Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
}
