### FontFallbackChain Unit Verification Design

This document describes the unit-level verification strategy for the `FontFallbackChain` class.

#### Verification Approach

`FontFallbackChain` is verified through its public API over synthetic faces and collections that the test helper
`SelectionTestFonts` builds in memory (over the shared `SyntheticFontBuilder`): the twelve Liberation faces (three
designs in four styles) and one face for each other standard family, each with the design (serif class, fixed pitch)
and style that the scenario needs. The collections are real `FontCollection` objects whose license and provenance
resources are never read. Identity is tested with a font file that is written to a temporary directory and read twice.
The real fonts of the packages are verified by the system tests (see *System Verification Design*), which assert that
their family names are the names of the standard order.

Unit tests reside in `FontFallbackChainTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required; the faces are real faces over synthetic font data
- **Isolation**: A chain is immutable, so tests share nothing that changes; the identity test has its own temporary
  directory

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception.

#### Test Scenarios

##### Fonts-FontFallbackChain-Standard: The Standard Order

**Tests**: `FontFallbackChain_StandardFamilyOrder_IsTheDocumentedOrder`,
`FontFallbackChain_CreateStandard_ArgumentOrder_DoesNotChangeTheChain`,
`FontFallbackChain_CreateStandard_MissingCollections_AreSkipped`,
`FontFallbackChain_CreateStandard_FamilyNames_AreComparedIgnoringCase`,
`FontFallbackChain_CreateStandard_UnknownFamilies_FollowTheStandardStages`,
`FontFallbackChain_Empty_OffersNothing`, `FontFallbackChain_NullArguments_AreRejected`

The families of the chain made from the six synthetic collections are, in order, the eight names of the standard order
in six stages (the three Liberation families are one stage); the reverse order, a rotation, and a shuffle of the
collections, and the array and the sequence overloads, give the same faces; a chain from one collection, from three, and
from none has only the stages of those collections (none is the empty chain); a lower-case and an upper-case name land
in their stages; a collection given twice and a face of another family are handled (the faces of other families follow,
one stage for each family, in the order given); the empty chain has no stage, no default, and no candidate; and a null
collection list, a null collection, a null face list, a null face, and a null primary are refused with the name of the
argument.

##### Fonts-FontFallbackChain-Custom: Caller Order, Append, And Prepend

**Tests**: `FontFallbackChain_Constructor_CallerOrder_IsKept`,
`FontFallbackChain_Append_AddsStagesAfterTheExistingOnes`,
`FontFallbackChain_Prepend_AddsStagesBeforeTheExistingOnes`,
`FontFallbackChain_FindDefault_ChoosesDesignThenStyleInTheFirstStage`

The constructor keeps the order given and drops a face that an earlier collection holds; `Append` returns a chain with
the stages after the existing ones (the faces of two families, a family spelled in two cases as one stage, a repeated
face and a face of the chain not added), leaves the original at six stages, and returns the same chain when nothing is
new; `Prepend` puts the stage first and makes its face the default; the default face for each design (monospace wins
over serif) and each style is the Liberation face of that design and style.

##### Fonts-FontFallbackChain-Candidates: Design, Style, Identity, Threads

**Tests**: `FontFallbackChain_FindDefault_MissingDesignOrStyle_FallsBackToTheClosestFace`,
`FontFallbackChain_GetCandidates_OneBestFacePerStageForTheDesignAndStyle`,
`FontFallbackChain_GetCandidates_PrimaryFace_IsExcludedByIdentity`,
`FontFallbackChain_GetCandidates_AliasOrCopyOfAChainFace_IsTheSameFace`,
`FontFallbackChain_GetCandidates_PrimaryWithStyleOverride_IsMatchedByTheOverride`,
`FontFallbackChain_GetCandidates_ConcurrentCalls_AreDeterministic`

A stage that lacks the design or the style gives the closest face (a design mismatch outweighs any style difference) and
of two equally close faces the first; the candidates for a bold monospace face start with Liberation Mono Bold, those
for an italic serif face with Liberation Serif Italic, and for a face whose design the font does not say with Liberation
Sans, with one face for each of the six stages and the five other families in order; the face of the chain that is the
primary leaves its stage out, and so does the same font file read separately, an alias of it, and a copy of its bytes
under another name (none of which `Append` or `Prepend` adds to the chain, nor a copy that is restyled); a regular face
that is restyled as bold italic gets the bold italic face of each stage, and a bold face restyled as regular gets the
regular one, while a restyled copy of a face of the chain is a primary whose own style choice is another face of its
stage, which is therefore offered; sixty-four concurrent requests give the same list.

##### Fonts-FontFallbackChain-CandidatesByTraits: A Font Without A Face

**Tests**: `FontFallbackChain_GetCandidates_DesignAndStyle_EqualThoseOfAPrimaryFaceWithThoseTraits`,
`FontFallbackChain_GetCandidates_DesignAndStyle_StartWithTheDefaultFace`

For all sixteen combinations of serif, fixed pitch, bold, and italic, and for the synthetic standard chain and the chain
of the real font packages (32 checks), the list for the flags equals, face by face and in order, the list of
`GetCandidates(FontFace)` for a synthetic primary face that is not in the chain and has those traits (fixed pitch wins
over serif in both), and has one face for each stage; the list for a bold serif request starts with the default face
`FindDefault` gives (Liberation Serif Bold), and the empty chain gives an empty list.

##### Fonts-FontFallbackChain-Weight: The Weight Overloads

**Tests**: `FontFallbackChain_FindDefault_Weight_ChoosesTheNearestWeightOfTheDesign`,
`FontFallbackChain_GetCandidates_Weight_OffersTheNearestWeightOfEachStage`,
`FontFallbackChain_GetCandidates_PrimaryFace_UsesTheWeightOfThePrimary`,
`FontFallbackChain_BoldFlagCalls_EqualTheCallsWithTheWeights700And400`,
`FontFallbackChain_Weight_OutOfRange_ThrowsArgumentOutOfRangeException`

A chain of a first stage with a family of the weights 300, 400, 700, and 800 and an italic 400 and a second stage with a
Regular and a Bold: the default face for 300, 400, 500, 600, 700, 800, 900, and 200 is the face that the matching order
gives (500 gives 400, 600 gives 700, 900 gives 800, 200 gives 300), the italic request gives the italic face whatever
the weight, and the empty chain gives nothing; the candidates for 300 are the Light face and the second stage's Regular,
those for 800 the ExtraBold face and the second stage's Bold, and for 600 a face of the weight 700 from each stage; the
candidates for a primary face that is not in the chain follow its weight (a label of 300 or 800 given by `WithStyle`, or
the bold flag, which is 700); the calls with the bold flag give the same default face and the same candidates as the
calls with the weights 700 and 400, for the chain of weights and the synthetic standard chain, in six combinations of
design, bold flag, and italic flag; and the weights 0, 1001, and -1 are refused by both overloads with
`ArgumentOutOfRangeException`, also for the empty chain, while 1 and 1000 are accepted.

#### Requirements Coverage

- **`Fonts-FontFallbackChain-Standard`**: seven tests above
- **`Fonts-FontFallbackChain-Custom`**: four tests above
- **`Fonts-FontFallbackChain-Candidates`**: six tests above
- **`Fonts-FontFallbackChain-CandidatesByTraits`**: two tests above
- **`Fonts-FontFallbackChain-Weight`**: five tests above

#### Intentional Differences From The Source

The unit has no counterpart in the source (CanvasNet had a static list of three fonts inside its glyph fallback); every
test is new. See the design of the unit for the differences in behavior.
