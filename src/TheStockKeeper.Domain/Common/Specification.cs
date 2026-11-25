using System.Linq.Expressions;

namespace TheStockKeeper.Domain.Common;

// Exercise 09 (given): a business criterion with a name, such as "copies on loan to this member".
// The criterion is an expression tree, so it can run in memory (IsSatisfiedBy) and can also be
// translated into a database query by an adapter that understands expression trees (Exercise 13).
public abstract class Specification<T>
{
    private Func<T, bool>? _predicate;

    public abstract Expression<Func<T, bool>> ToExpression();

    // Compiles the expression once per specification instance, then reuses the delegate.
    public bool IsSatisfiedBy(T candidate) => (_predicate ??= ToExpression().Compile())(candidate);
}
