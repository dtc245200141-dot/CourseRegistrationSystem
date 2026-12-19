namespace Messaging.Contracts;

public class RegistrationEvent
{
    public int RegistrationId { get; set; }

    public int StudentId { get; set; }

    public int CourseId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public DateTime OccurredAtUtc { get; set; }
}