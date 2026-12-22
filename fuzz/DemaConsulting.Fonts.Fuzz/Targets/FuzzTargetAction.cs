namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     The signature of a fuzz target: one function that feeds one input to one real <c>DemaConsulting.Fonts</c> code
///     path.
/// </summary>
/// <remarks>
///     A target returns normally when the input was handled, which includes the case that the library rejects the input
///     with the one exception that its API documents for malformed font data (<see cref="InvalidDataException"/>). It
///     throws when the input exposed a defect: any other exception, and any disagreement between two paths that must
///     agree. A hang, an out-of-memory condition, and a stack overflow cannot be caught; the limits of the libFuzzer
///     driver find them. A target is stateless between calls so that an input reproduces the same result in the
///     libFuzzer mode, in the replay mode, and in the replay tests. The input is an array, not a span, because the
///     replay tests compile the targets for every test framework of the repository, including .NET Framework.
/// </remarks>
/// <param name="data">The raw bytes of the input. The target does not keep or change them.</param>
internal delegate void FuzzTargetAction(byte[] data);
