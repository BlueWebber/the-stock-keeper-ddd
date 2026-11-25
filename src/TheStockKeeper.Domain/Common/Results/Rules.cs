// The results framework (Exercise 13, Part 0 B; one file per type in this folder since 13b). This file holds only the
// rules and the type map. Parse with a value object's factory: a Result<T>, typed, its value at the root. The rules
// are numbered as in the brief; the code that enforces each one says its number (// R8).
// R1  A throw that could depend on the outcome happens whatever the outcome, so any test that runs the code finds it:
//     results keep their places (slots, check placement) and how many results went in, success or not.
//     Exceptions: R10, R15–R18 (reads and branch checks happen on one branch by nature), R19, R20.
// R2  The use case decides where a result belongs: .Under(field), or general (a toast, `generalErrors` on the wire). The
//     Domain never decides for the request: it rejects at the root, or under a parameter it names. (A convention.)
// R3  Paths are canonical: no blank or dotted segment; each segment starts uppercase (amount and Amount are one path).
// R4  Something general has no path.
// R5  Nothing goes under a field once general: the request isn't part of one of its fields.
// R6  .AsGeneral() regroups ONE result: everything general, paths dropped, values too. A collected result (2+ parts)
//     can't be regrouped: make each part general before collecting it. A general reason must make sense alone.
// R7  .AsGeneralUnlessNamed() makes only the unplaced general; named things stay. The default; .AsGeneral() when the
//     page has no field for the rules the Domain names. Neither silences R8.
// R8  Collect: everything it gets is placed (named or general), values and checks alike, whatever the outcome.
//     Outside Collect an unplaced result is fine: the handler places it.
// R9  Collect: no two values at one place (two general values included), whatever the outcome.
// R10 Collect: a failure is one kind: Rejected (422), NotFound (404), Conflict (409: someone saved first), Unavailable
//     (503: something needed is down, try again later). Only throws when both kinds fail.
// R11 Collect takes only Result and Result<T>.
// R12 Every issue has a reason: a code (one word, no whitespace; its format is the app's convention, ours dotted
//     lowerCamel: loan.limitReached) and parameters (JSON's atoms: a string, a number held as a decimal that a double
//     holds exactly (an integer within ±(2^53 - 1), a fraction with at most 15 significant digits), or a bool; anything else converted where the reason is declared; names one word).
//     No message: the client owns the wording (13b).
// R13 Every failure has at least one issue.
// R14 Entries are canonical: sorted (path, flag, code, parameters), identical issues are one, equal by content and kind.
// R15 Read values only from a checked success: `if (collected is not Success success) return
//     collected.GetFailure();` then `success.GetResult<T>(ending)`: the one value whose full path or unique ending
//     that is; nothing, several or the wrong type throws.
// R16 A failure's subtree is read from the root: `failure.GetTree(path)`, null if nothing failed there.
// R17 GetFailure() only on a failure.
// R18 Escape hatches, for callers that know the value is valid: Expect(reason) (preferred), Unwrap(). They throw.
// R19 Nothing reaches the edge unplaced: an issue with neither a path nor the general flag is a logged 500 (Api).
// R20 A single result needs no Collect: `if (x is not Success<T> success) return x.GetFailure();` then
//     `success.Content`. A failure returned that way is placed by whoever hands it to the edge (Under, AsGeneral);
//     returned unnamed, it's fine for a caller that places it (a domain helper). Checked by R19 (failure only).
//
// The pieces, top to bottom (what callers touch is marked ←):
//
//   Result ←                       union: Success | Failure. What a use case or a rule returns.
//   Result<T> ←                    union: Success<T> | Failure. What a factory returns: one typed value, or why not.
//   ├── Success<T> ←               one typed value plus its path (root until Under). Content, Unwrap, Expect read it.
//   └── Failure ←                  union: Rejected | NotFound | Conflict | Unavailable. Exactly one kind; GetFailure()
//                                  returns it.
//
//   PathCollection<TSelf, TEntry>  shared base: entries in canonical order, equality, Under, AsGeneral(UnlessNamed).
//   ├── Success ←                  the collected values (NamedValue entries); GetResult<T>(ending) reads them.
//   └── FailureCollection<TSelf>   adds "at least one issue" and GetTree(path).
//       ├── Rejected ←             a rule refused the request (422)
//       ├── NotFound ←             something looked up doesn't exist (404)
//       ├── Conflict ←             someone else saved first (409)
//       └── Unavailable ←          something needed is down right now (503, try again later)
//
//   Placed<TSelf>                  an entry with a place (a path, or general); Under/AsGeneral written once here.
//   ├── Issue ←                    one failed rule: path + reason (every failure kind holds these)
//   │     └── Reason               code + parameters, declared once per rule in an XErrors class
//   ├── NamedValue                 one collected value: path + value (Success holds these)
//   └── Place (internal)           where a value goes, or would have gone: a failed result keeps it, so Collect refuses
//                                  two values at one place whatever the outcome.
//
//   Paths (internal)               path rules: validation, canonical form, ordering, matching, display.
//   Misuse (internal)              every exception the framework throws, one method per misuse (a caller bug).
//   IHasPlaces (internal)          what Collect reads from any result without knowing its T: slots, check
//                                  placement and part count (whatever the outcome), and the values.
