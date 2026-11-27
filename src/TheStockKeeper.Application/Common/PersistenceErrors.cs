using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.Common;

public static class PersistenceErrors
{
    public static readonly Reason Conflict = new("resource.conflict");

    public static readonly Reason PersonNotFound = new("person.notFound");

    public static readonly Reason ProductNotFound = new("product.notFound");

    public static readonly Reason InvoiceNotFound = new("invoice.notFound");
}
