using System.Collections.Immutable;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.People;

public sealed record PersonRole
{
    public static readonly PersonRole Customer = new("Customer");
    public static readonly PersonRole Supplier = new("Supplier");
    public static readonly ImmutableArray<PersonRole> All = [Customer, Supplier];

    public string Value { get; }

    private PersonRole(string value)
    {
        Value = value;
    }

    public static Result<PersonRole> From(string role)
    {
        // rule: one of the known roles
        if (All.FirstOrDefault(r => r.Value == role) is not { } found)
        {
            return new Rejected(PersonErrors.Role.DisallowedRole);
        }

        return new Success<PersonRole>(found);
    }

    public override string ToString()
    {
        return Value;
    }
}
