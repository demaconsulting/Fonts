### GenericFontFamilies Unit Verification Design

This document describes the unit-level verification strategy for the `GenericFontFamilies` class.

#### Verification Approach

`GenericFontFamilies` is verified directly through its public static methods with literal inputs: the keywords, the
aliases, names that are not recognized, and lists that exercise every rule of the splitter (quotes, commas, empty names,
every kind of backslash escape, line continuations, and the white space that a hexadecimal escape consumes). One test
sweeps every text of up to four characters over the characters that change the state of the parser, including lone
surrogates, and asserts that no text throws. The same code is driven by the `families` fuzz target, whose seeds are
replayed in the build (see the SharpFuzz and LibFuzzer verification).

The test cases are those of the source of this unit (CanvasNet), ported unchanged, plus the sweep.

Unit tests reside in `GenericFontFamiliesTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required; the class is stateless
- **Isolation**: No shared state

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception.

#### Test Scenarios

##### Fonts-GenericFontFamilies-Classify: Keywords, Aliases, Other Names

**Tests**: `GenericFontFamilies_TryClassify_Keywords_AreClassifiedWithAndWithoutAliases`,
`GenericFontFamilies_TryClassify_Aliases_AreClassifiedOnlyWhenRequested`,
`GenericFontFamilies_TryClassify_AddedSerifAndMonospaceAliases_AreClassifiedOnlyWhenRequested`,
`GenericFontFamilies_TryClassify_NotoSans_IsNotAnAlias`,
`GenericFontFamilies_TryClassify_OtherNames_AreNotClassified`

Every keyword, in any case, is classified with and without the aliases and gives the right design; an alias such as
`Arial`, `Times New Roman`, or `Liberation Mono` is classified only when the aliases are requested; each of the 24 names
that this library adds to the alias table of CanvasNet (`Noto Serif` and `DejaVu Serif`, `Constantia`, `Baskerville`,
`Charter`, `Source Serif Pro`, `Droid Serif`, `Hoefler Text`, `Didot`, `Century Schoolbook`, and `Bookman Old Style` as
serif; `Noto Sans Mono`, `Noto Mono`, `Source Code Pro`, `Fira Code`, `Fira Mono`, `Cascadia Code`, `Cascadia Mono`,
`JetBrains Mono`, `Roboto Mono`, `Ubuntu Mono`, `SF Mono`, `Andale Mono`, and `Lucida Sans Typewriter` as monospace) is
classified with the expected design only when the aliases are requested, in either case; `Noto Sans` and the other Noto
family names are not aliases (a resolver finds those fonts by name); an unknown name, an
empty or null name, a name with a leading space, and a quoted name are not classified, and the outputs are false.

##### Fonts-GenericFontFamilies-Split: Quotes, Escapes, Continuations, Hostile Text

**Tests**: `GenericFontFamilies_SplitFamilyList_HonorsQuotesAndDropsEmptyNames`,
`GenericFontFamilies_SplitFamilyList_HonorsBackslashEscapes`,
`GenericFontFamilies_SplitFamilyList_HandlesBackslashNewline`,
`GenericFontFamilies_SplitFamilyList_HostileText_NeverThrows`

A list is split at the commas outside quotes with the quotes and the white space dropped and the empty names omitted; an
escaped quote, comma, or backslash is that character; a hexadecimal escape (one to six digits, one optional CSS white
space) is that code point, and zero, a surrogate, and a value beyond Unicode become U+FFFD; a trailing backslash is
dropped; a backslash before a newline of any kind (CR LF as one) joins the lines inside a string and makes the list
invalid outside one, and the white space that a hexadecimal escape consumes is CSS white space and not a no-break space;
and the sweep of 41,370 hostile texts ends with a list for each.

#### Requirements Coverage

- **`Fonts-GenericFontFamilies-Classify`**: the five TryClassify tests
- **`Fonts-GenericFontFamilies-Split`**: the four SplitFamilyList tests

#### Intentional Differences From The Source

The test cases are unchanged; the sweep test is new, and the namespace and the names of the tests follow this
repository's convention. The alias table has additions (see the design of the unit): the tests of the added names and of
`Noto Sans` are new, and every name that CanvasNet knows keeps the design that its test gives it.
