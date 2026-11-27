namespace MeetingNotesAPI.Identity;

public sealed class MeetingTagAssignment
{
    public required string MeetingId { get; set; }
    public int TagId { get; set; }
}
