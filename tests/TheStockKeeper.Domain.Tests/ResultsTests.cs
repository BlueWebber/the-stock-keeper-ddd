using TheStockKeeper.Domain.Common.Results;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

// The results framework's rules (Common/Results/Rules.cs), one region per rule, through the public surface only.
// R2 and R20 are conventions for callers (the Domain rejects at the root; a single result is read directly): the
// domain tests show the first ("(root): …" everywhere), and R19 is the Api's (see the Api tests). R13 is enforced by
// construction: every failure kind's constructor requires a reason.
public sealed class ResultsTests
{
    private static readonly Reason TooShort = new("name.tooShort", ("min", 2));
    private static readonly Reason Missing = new("product.notFound");

    // R1: a throw that could depend on the outcome happens whatever the outcome.

    [Fact]
    public void R1_a_misplaced_value_throws_on_success_too_not_only_on_the_day_it_fails()
    {
        Result<int> passes = new Success<int>(1);
        Result<int> fails = new Rejected(TooShort);

        Assert.Throws<ArgumentException>(() =>
            Result.Collect(passes.Under("quantity"), passes.Under("quantity"))
        );
        Assert.Throws<ArgumentException>(() =>
            Result.Collect(fails.Under("quantity"), fails.Under("quantity"))
        );
    }

    // R3: paths are canonical.

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("lines.quantity")]
    public void R3_a_segment_is_one_non_blank_name(string segment) =>
        Assert.Throws<ArgumentException>(() => Refused().Under(segment));

    [Fact]
    public void R3_names_differing_only_in_their_first_letter_are_one_path()
    {
        Assert.Equal(["Quantity: name.tooShort { min = 2 }"], Issues(Refused().Under("quantity")));

        Result<int> value = new Success<int>(1);
        Assert.Throws<ArgumentException>(() =>
            Result.Collect(value.Under("quantity"), value.Under("Quantity"))
        );
    }

    // R4: something general has no path.

    [Fact]
    public void R4_an_issue_cannot_be_both_general_and_under_a_field() =>
        Assert.Throws<ArgumentException>(() => new Issue(["Name"], TooShort, isGeneral: true));

    [Fact]
    public void R4_making_an_issue_general_drops_its_path() =>
        Assert.Equal(
            ["(general): name.tooShort { min = 2 }"],
            Issues(Refused().Under("name").AsGeneral())
        );

    // R5: nothing goes under a field once general.

    [Fact]
    public void R5_a_general_issue_cannot_be_put_under_a_field() =>
        Assert.Throws<InvalidOperationException>(() => Refused().AsGeneral().Under("name"));

    // R6: AsGeneral regroups one result, never a collected one.

    [Fact]
    public void R6_a_collected_result_cannot_be_made_general_as_a_whole() =>
        Assert.Throws<InvalidOperationException>(() =>
            Result.Collect(Refused().Under("name"), Refused().Under("note")).AsGeneral()
        );

    [Fact]
    public void R6_making_each_part_general_before_collecting_is_fine() =>
        Assert.Equal(
            ["(general): name.tooShort { min = 2 }", "(general): product.notFound"],
            Issues(Result.Collect(Refused().AsGeneral(), NotNamed().AsGeneral()))
        );

    // R7: AsGeneralUnlessNamed makes only the unplaced general.

    [Fact]
    public void R7_only_unnamed_issues_become_general() =>
        Assert.Equal(
            ["(general): product.notFound", "Name: name.tooShort { min = 2 }"],
            Issues(
                Result.Collect(
                    Refused().Under("name").AsGeneralUnlessNamed(),
                    NotNamed().AsGeneralUnlessNamed()
                )
            )
        );

    // R8: everything Collect gets is placed, whatever the outcome.

    [Fact]
    public void R8_an_unplaced_check_is_refused_even_when_it_passed() =>
        Assert.Throws<ArgumentException>(() => Result.Collect(Passed(), Refused().Under("name")));

    [Fact]
    public void R8_an_unplaced_value_is_refused_even_when_it_passed()
    {
        Result<int> value = new Success<int>(1);

        Assert.Throws<ArgumentException>(() => Result.Collect(value, Passed().Under("name")));
    }

    [Fact]
    public void R8_outside_collect_an_unplaced_result_is_fine() =>
        Assert.Equal(["(root): name.tooShort { min = 2 }"], Issues(Refused()));

    // R9: no two values at one place, whatever the outcome.

    [Fact]
    public void R9_two_values_at_one_place_are_refused_even_when_both_passed()
    {
        Result<int> one = new Success<int>(1);

        Assert.Throws<ArgumentException>(() =>
            Result.Collect(one.Under("quantity"), one.Under("quantity"))
        );
    }

    [Fact]
    public void R9_two_general_values_are_refused()
    {
        Result<int> one = new Success<int>(1);

        Assert.Throws<ArgumentException>(() => Result.Collect(one.AsGeneral(), one.AsGeneral()));
    }

    [Fact]
    public void R9_several_checks_may_judge_the_same_field() =>
        Assert.Equal(
            ["Name: name.tooShort { min = 2 }", "Name: product.notFound"],
            Issues(Result.Collect(Refused().Under("name"), NotNamed().Under("name")))
        );

    // R10: a failure is one kind; Collect throws only when two kinds fail.

    [Fact]
    public void R10_two_kinds_of_failure_cannot_be_collected()
    {
        Result notFound = new NotFound(Missing);

        Assert.Throws<ArgumentException>(() =>
            Result.Collect(Refused().Under("name"), notFound.Under("product"))
        );
    }

    [Fact]
    public void R10_failures_of_one_kind_keep_their_kind()
    {
        Result notFound = new NotFound(Missing);

        var collected = Result.Collect(
            notFound.Under("product"),
            notFound.Under("counterparty"),
            Passed().Under("note")
        );

        Assert.IsType<NotFound>(Kind(collected));
    }

    // R11: Collect takes only Result and Result<T>.

    [Fact]
    public void R11_collect_refuses_anything_but_a_result()
    {
        var failure = Refused().Under("name").GetFailure();

        Assert.Throws<ArgumentException>(() => Result.Collect(failure));
    }

    // R12: a reason is a code and JSON-atom parameters.

    [Theory]
    [InlineData("")]
    [InlineData("name too short")]
    public void R12_a_code_is_one_word(string code) =>
        Assert.Throws<ArgumentException>(() => new Reason(code));

    [Theory]
    [InlineData("")]
    [InlineData("max length")]
    public void R12_a_parameter_name_is_one_word(string name) =>
        Assert.Throws<ArgumentException>(() => new Reason("name.tooLong", (name, 1)));

    [Fact]
    public void R12_a_parameter_is_named_once() =>
        Assert.Throws<ArgumentException>(() => new Reason("name.tooLong", ("max", 1), ("max", 2)));

    [Fact]
    public void R12_parameters_are_json_atoms() =>
        Assert.Throws<ArgumentException>(() =>
            new Reason("issueDate.inTheFuture", ("at", DateTime.UtcNow))
        );

    [Fact]
    public void R12_strings_bools_and_numbers_are_atoms() =>
        _ = new Reason("x.y", ("text", "a"), ("flag", true), ("whole", 3), ("fraction", 0.25m));

    [Fact]
    public void R12_a_number_must_survive_a_double_on_the_client()
    {
        _ = new Reason("x.y", ("n", 9_007_199_254_740_991L)); // 2^53 - 1
        Assert.Throws<ArgumentException>(() => new Reason("x.y", ("n", 9_007_199_254_740_992L)));
        Assert.Throws<ArgumentException>(() => new Reason("x.y", ("n", 0.1234567890123456m))); // 16 significant digits
    }

    // R14: entries are canonical.

    [Fact]
    public void R14_identical_issues_are_one() =>
        Assert.Equal(
            ["Name: name.tooShort { min = 2 }"],
            Issues(Result.Collect(Refused().Under("name"), Refused().Under("name")))
        );

    [Fact]
    public void R14_the_order_results_are_collected_in_does_not_matter() =>
        Assert.Equal(
            Result.Collect(Refused().Under("name"), Refused().Under("note")),
            Result.Collect(Refused().Under("note"), Refused().Under("name"))
        );

    [Fact]
    public void R14_reasons_are_equal_by_code_and_parameters() =>
        Assert.Equal(new Reason("name.tooShort", ("min", 2)), TooShort);

    [Fact]
    public void R14_the_same_issues_of_different_kinds_are_different_failures() =>
        Assert.NotEqual<Result>(new NotFound(Missing), new Rejected(Missing));

    // R15: values are read only from a checked success, by full path or unique ending.

    [Fact]
    public void R15_values_are_read_by_their_ending()
    {
        Result<int> quantity = new Success<int>(3);
        Result<string> name = new Success<string>("Rice");

        var success = Assert.IsType<Success>(
            Result
                .Collect(quantity.Under("quantity").Under("1").Under("lines"), name.Under("name"))
                .Value
        );

        Assert.Equal(3, success.GetResult<int>("quantity"));
        Assert.Equal(3, success.GetResult<int>("lines", "1", "quantity"));
        Assert.Equal("Rice", success.GetResult<string>("name"));
    }

    [Fact]
    public void R15_an_ending_that_matches_nothing_several_values_or_the_wrong_type_throws()
    {
        Result<int> quantity = new Success<int>(3);
        var success = Assert.IsType<Success>(
            Result
                .Collect(
                    quantity.Under("quantity").Under("1").Under("lines"),
                    quantity.Under("quantity").Under("2").Under("lines")
                )
                .Value
        );

        Assert.Throws<InvalidOperationException>(() => success.GetResult<int>("discount"));
        Assert.Throws<InvalidOperationException>(() => success.GetResult<int>("quantity"));
        Assert.Throws<InvalidOperationException>(() =>
            success.GetResult<string>("lines", "1", "quantity")
        );
    }

    // R16: a failure's subtree is read from the root.

    [Fact]
    public void R16_a_subtree_is_re_rooted_and_empty_branches_are_null()
    {
        var failure = Result.Collect(
            Refused().Under("quantity").Under("2").Under("lines"),
            Refused().Under("name")
        );
        var rejected = Assert.IsType<Rejected>(Kind(failure));

        Result line = rejected.GetTree("lines", "2")!;
        Assert.Equal(["Quantity: name.tooShort { min = 2 }"], Issues(line));
        Assert.Null(rejected.GetTree("lines", "1"));
    }

    // R17: GetFailure only on a failure.

    [Fact]
    public void R17_asking_a_success_for_its_failure_throws() =>
        Assert.Throws<InvalidOperationException>(() => Passed().GetFailure());

    // R18: the escape hatches throw on a failure.

    [Fact]
    public void R18_expect_and_unwrap_return_a_success_and_throw_on_a_failure()
    {
        Result<int> passes = new Success<int>(3);
        Result<int> fails = new Rejected(TooShort);

        Assert.Equal(3, passes.Expect("a constant should be valid"));
        Assert.Equal(3, passes.Unwrap());
        var thrown = Assert.Throws<InvalidOperationException>(() =>
            fails.Expect("a constant should be valid")
        );
        Assert.Contains("a constant should be valid", thrown.Message);
        Assert.Throws<InvalidOperationException>(() => fails.Unwrap());
    }

    private static Result Refused() => new Rejected(TooShort);

    private static Result Passed() => new Success();

    // A rejection the Domain left unplaced, so the use case decides; a second code keeps the issues apart.
    private static Result NotNamed() => new Rejected(Missing);
}
