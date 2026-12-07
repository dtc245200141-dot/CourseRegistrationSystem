namespace Registration.Api.Models;

public sealed record CourseRegistration(
    int Id,
    int StudentId,
    int CourseId,
    string Status
);