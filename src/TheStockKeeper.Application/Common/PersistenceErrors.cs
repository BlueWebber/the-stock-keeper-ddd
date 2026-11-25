using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Common;

public static class PersistenceErrors
{
    public static readonly Reason Conflict = new("resource.conflict");

    public static readonly Reason PersonNotFound = new("person.notFound");
}
