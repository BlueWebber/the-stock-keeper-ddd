using TheStockKeeper.Domain.Common.Results;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

// The results framework's core rules, through its public surface. Rule numbers refer to Common/Results/Rules.cs.
public sealed class ResultsTests
{
    private static readonly Reason TooShort = new("name.tooShort", ("min", 2));
    private static readonly Reason Missing = new("product.notFound");

    [Fact]
    public void Under_builds_the_path_from_the_inside_out() =>
        Assert.Equal(
            ["Lines.2.Quantity: name.tooShort { min = 2 }"],
            Issues(Refused().Under("quantity").Under("2").Under("lines"))
        );

    [Fact]
    public void Collect_reports_every_failure_at_its_place() =>
        Assert.Equal(
            ["Name: name.tooShort { min = 2 }", "Note: name.tooShort { min = 2 }"],
            Issues(
                Result.Collect(
                    Refused().Under("name"),
                    Refused().Under("note"),
                    Passed().Under("phone")
                )
            )
        );

    [Fact]
    public void Collect_hands_back_the_values_by_name()
    {
        Result<int> quantity = new Success<int>(3);
        Result<string> name = new Success<string>("Rice");

        var collected = Result.Collect(quantity.Under("quantity"), name.Under("name"));

        var success = Assert.IsType<Success>(collected.Value);
        Assert.Equal(3, success.GetResult<int>("quantity"));
        Assert.Equal("Rice", success.GetResult<string>("name"));
    }

    [Fact]
    public void Collect_refuses_an_unplaced_result_even_when_it_passed() => // R1, R8
        Assert.Throws<ArgumentException>(() => Result.Collect(Passed(), Refused().Under("name")));

    [Fact]
    public void Collect_refuses_two_values_at_one_place_even_when_both_passed() // R9
    {
        Result<int> one = new Success<int>(1);

        Assert.Throws<ArgumentException>(() =>
            Result.Collect(one.Under("quantity"), one.Under("quantity"))
        );
    }

    [Fact]
    public void A_failure_is_one_kind() // R10
    {
        Result notFound = new NotFound(Missing);

        Assert.Throws<ArgumentException>(() =>
            Result.Collect(Refused().Under("name"), notFound.Under("product"))
        );
    }

    [Fact]
    public void General_issues_have_no_path() =>
        Assert.Equal(
            ["(general): name.tooShort { min = 2 }"],
            Issues(Refused().Under("name").AsGeneral())
        );

    [Fact]
    public void Only_unnamed_issues_become_general() =>
        Assert.Equal(
            ["(general): product.notFound", "Name: name.tooShort { min = 2 }"],
            Issues(
                Result.Collect(
                    Refused().Under("name").AsGeneralUnlessNamed(),
                    NotNamed().AsGeneralUnlessNamed()
                )
            )
        );

    [Fact]
    public void A_collected_result_cannot_be_made_general_as_a_whole() => // R6
        Assert.Throws<InvalidOperationException>(() =>
            Result.Collect(Refused().Under("name"), Refused().Under("note")).AsGeneral()
        );

    [Theory]
    [InlineData("")]
    [InlineData("name too short")]
    public void A_code_is_one_word(string code) => // R12
        Assert.Throws<ArgumentException>(() => new Reason(code));

    [Fact]
    public void Parameters_are_json_atoms() => // R12
        Assert.Throws<ArgumentException>(() =>
            new Reason("issueDate.inTheFuture", ("at", DateTime.UtcNow))
        );

    [Fact]
    public void Reasons_are_equal_by_code_and_parameters() =>
        Assert.Equal(new Reason("name.tooShort", ("min", 2)), TooShort);

    private static Result Refused() => new Rejected(TooShort);

    private static Result Passed() => new Success();

    // A rejection the Domain left unplaced, so the use case decides (here: general). A second kind of code keeps the
    // two issues apart in the assertion.
    private static Result NotNamed() => new Rejected(Missing);
}
