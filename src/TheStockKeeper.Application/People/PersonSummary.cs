using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public sealed record PersonSummary
{
    public required PersonId Id { get; init; }
    public required PersonName Name { get; init; }
    public PersonEmail? Email { get; init; }
    public PersonPhone? Phone { get; init; }

    public PersonNote? Note { get; init; }
}
