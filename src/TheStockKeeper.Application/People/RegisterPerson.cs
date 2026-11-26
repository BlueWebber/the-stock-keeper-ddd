using TheStockKeeper.Application.Common;
using TheStockKeeper.Domain.Common.Results;
using TheStockKeeper.Domain.People;

namespace TheStockKeeper.Application.People;

public sealed record RegisterPersonCommand
{
    public required string Name { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? Note { get; init; }
    public required string Role { get; init; }
}

public sealed class RegisterPersonHandler(
    IPersonRepository personRepository,
    IUnitOfWork unitOfWork
)
{
    public async Task<Result<PersonSummary>> HandleAsync(
        RegisterPersonCommand command,
        CancellationToken ct
    )
    {
        var parsed = Result.Collect(
            PersonName.Create(command.Name).Under(nameof(command.Name)),
            Result.Optional(command.Email, PersonEmail.Create).Under(nameof(command.Email)),
            Result.Optional(command.Phone, PersonPhone.From).Under(nameof(command.Phone)),
            Result.Optional(command.Note, PersonNote.Create).Under(nameof(command.Note)),
            PersonRole.From(command.Role).Under(nameof(command.Role))
        );

        if (parsed is not Success parseSuccess)
        {
            return parsed.GetFailure();
        }

        var name = parseSuccess.GetResult<PersonName>(nameof(command.Name));
        var email = parseSuccess.GetResult<Optional<PersonEmail>>(nameof(command.Email));
        var phone = parseSuccess.GetResult<Optional<PersonPhone>>(nameof(command.Phone));
        var note = parseSuccess.GetResult<Optional<PersonNote>>(nameof(command.Note));
        var role = parseSuccess.GetResult<PersonRole>(nameof(command.Role));

        var register = Person.Register(name, email, phone, note, role);

        if (register is not Success<Person> { Content: var person })
        {
            return register.AsGeneral().GetFailure();
        }

        personRepository.Add(person);

        if (await unitOfWork.SaveChangesAsync(ct) is Failure failure)
        {
            return failure.AsGeneral();
        }

        return new Success<PersonSummary>(PersonSummary.From(person));
    }
}
