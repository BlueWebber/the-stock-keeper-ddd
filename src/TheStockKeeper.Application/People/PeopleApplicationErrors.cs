using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Application.People;

public static class PeopleApplicationErrors
{
    public static readonly Reason PageLessThanOne = new("page.lessThanOne");
}
