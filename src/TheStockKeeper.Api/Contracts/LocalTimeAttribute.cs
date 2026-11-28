using System.ComponentModel.DataAnnotations;

namespace TheStockKeeper.Api.Contracts;

// The contract speaks local (Cairo) wall-clock time only. System.Text.Json reads a time without an offset as
// Kind = Unspecified; with Z it's Utc, with +02:00 it's converted to the machine's Local. Anything but Unspecified had
// an offset, so it's refused instead of guessed at. Null passes: [Required] owns absence.
[AttributeUsage(AttributeTargets.Property)]
internal sealed class LocalTimeAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is not DateTime time || time.Kind is DateTimeKind.Unspecified;
}
