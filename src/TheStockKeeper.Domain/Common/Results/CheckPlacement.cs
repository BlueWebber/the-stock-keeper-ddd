namespace TheStockKeeper.Domain.Common.Results;

// R1, R8
// A check is a rule that only answers "allowed or not", with nothing to hand back: a plain Result (not Result<T>),
// either Success with no value or a failure. `copy.LendTo(memberId)`, `member.Borrow(copyId, today)`,
// `OneCopyPerBook.CanBorrow(...)`: a yes/no about something the caller already has. Its opposite is a value: a parse
// or a lookup, a Result<T> whose success carries the thing (`Email.Create(text)`, `FindByIdAsync(id)`).
//
// Why a check needs its own placement. A value has a slot (its place, kept on both branches), and Collect refuses two
// values in one slot. A check has no slot: several checks may judge the same field (the copy's "already on loan" and
// "a copy of this book is already borrowed" both under copyId), so all a check records is whether it was named, made
// general, or left unplaced. And it must record that even when it passed: a passed check leaves no issue to look at,
// so without this a forgotten Under would only throw on the day the rule rejects (R1). With it, Collect refuses an
// unplaced check whether or not it passed. Outside Collect an unplaced check is fine: the handler places it later.
//
// In a handler (BorrowCopy):
//   Result.Collect(
//       copy.LendTo(memberId).Under(nameof(command.CopyId)),             // a check, Named
//       member.Borrow(copyId, today).AsGeneralUnlessNamed());             // a check, General (or Named, see R7)
//   Result.Collect(MemberId.From(command.MemberId).Under(...), ...);   // values: their slots, no check (None)
//
// A collected result sums up the checks inside it: General if any is, else Named if any is, else None.
internal enum CheckPlacement
{
    // No check inside, so nothing to place: the result holds values, which carry their own places (its slots).
    // - Every Result<T>, passed or failed: a typed result is one value, not a check.
    // - A Result holding values: only Collect builds one.
    // - Collect of values only (typed results, or values-only results), passed or failed.
    // - Moves keep it: Under, AsGeneral and AsGeneralUnlessNamed don't invent a check.
    // The zero value, so a default means "nothing to place", never "a check nobody placed".
    None,

    // A check nobody has placed yet: about something, but not saying what.
    // - A check that passed: `Result check = new Success();` (or a rule returning Success).
    // - A failure converted to Result with any issue still at the root, not general: `Result r = new Rejected(reason);`.
    // - Never comes out of Collect: Collect refuses it, passed or failed (R8), so a forgotten Under fails every test
    //   that runs it. Outside Collect it's fine, until the edge: an unplaced issue reaching it throws (R19).
    Unplaced,

    // Named under a field (and not general).
    // - Under(name) on an unplaced or named check, passed or failed.
    // - A failure converted to Result whose issues are all named: `new Rejected(reason).Under("Email")`.
    // - Collect with at least one named check and no general one.
    // - AsGeneralUnlessNamed keeps it (named stays named).
    Named,

    // About the whole request (a toast, `generalErrors` on the wire).
    // - AsGeneral() on an unplaced or named check (on one result only: a collected one throws, R6).
    // - AsGeneralUnlessNamed() on an unplaced check.
    // - A failure converted to Result with a general issue and none unplaced (a mix of named and general included).
    // - Collect with at least one general check.
    // - Under(name) on it throws (R5): a field can't hold what's about the whole request.
    General,
}
