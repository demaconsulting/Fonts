namespace DemaConsulting.Fonts.Fuzz.Seeds;

/// <summary>
///     A small deterministic pseudo-random sequence (SplitMix64) for the damaged seeds.
/// </summary>
/// <remarks>
///     The seeds must not change when they are regenerated, on any runtime, so the sequence is part of the harness. It
///     has no security purpose: it only chooses which byte of a seed to change.
/// </remarks>
internal sealed class Sequence
{
    /// <summary>The state of the generator.</summary>
    private ulong _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Sequence"/> class.
    /// </summary>
    /// <param name="seed">The seed.</param>
    internal Sequence(ulong seed)
    {
        _state = seed;
    }

    /// <summary>
    ///     Gets the next number of the sequence.
    /// </summary>
    /// <param name="minimum">The smallest value, inclusive.</param>
    /// <param name="maximum">The largest value, exclusive.</param>
    /// <returns>A number of the range.</returns>
    internal int Next(int minimum, int maximum)
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        z ^= z >> 31;
        return minimum + (int)(z % (ulong)(maximum - minimum));
    }
}
