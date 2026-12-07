
namespace Registration.Api.Models;

public sealed record Course(
    int Id,
    string Code,
    string Name,
    int Capacity,
    int RegisteredCount
);
