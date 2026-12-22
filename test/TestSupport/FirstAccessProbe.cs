using System.Reflection;
#if NET
using System.Runtime.Loader;
#endif

namespace DemaConsulting.Fonts.TestSupport;

/// <summary>
///     The outcome of <see cref="FirstAccessProbe.ReadStaticPropertyOnFirstAccess"/>.
/// </summary>
internal sealed class FirstAccessResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FirstAccessResult"/> class.
    /// </summary>
    /// <param name="freshType">The type of the fresh copy of the package assembly that the threads accessed.</param>
    /// <param name="values">The value that each thread read.</param>
    public FirstAccessResult(Type freshType, IReadOnlyList<object?> values)
    {
        FreshType = freshType;
        Values = values;
    }

    /// <summary>
    ///     Gets the type of the fresh copy of the package assembly that the threads accessed; it is not the type that the
    ///     test project references, so its static members had not been initialized before the threads started.
    /// </summary>
    public Type FreshType { get; }

    /// <summary>
    ///     Gets the value that each thread read from the static property, one entry per thread.
    /// </summary>
    public IReadOnlyList<object?> Values { get; }
}

/// <summary>
///     Provokes the first access of the static members of a font package type from several threads at the same moment.
/// </summary>
/// <remarks>
///     <para>
///         The font packages initialize their faces and collection in the type initializer of one static class. Once any
///         test has touched that class, a later concurrency test only sees an initialized type. The probe therefore
///         loads a second, fresh copy of the package assembly (a new assembly load context on .NET, a second load from
///         the bytes on .NET Framework), whose static class has not run its initializer yet, and releases all threads
///         at once to read a static property of that copy.
///     </para>
///     <para>
///         The source file is shared (linked) by every test project of the repository; it lives in
///         <c>test/TestSupport</c>.
///     </para>
/// </remarks>
internal static class FirstAccessProbe
{
    /// <summary>
    ///     Reads a static property of a fresh copy of a package type from several threads that start together.
    /// </summary>
    /// <param name="packageType">The static class of the package that the test project references.</param>
    /// <param name="propertyName">The name of the public static property to read.</param>
    /// <param name="threadCount">The number of threads.</param>
    /// <returns>The fresh type and the value that each thread read.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the property does not exist or a thread failed.</exception>
    public static FirstAccessResult ReadStaticPropertyOnFirstAccess(Type packageType, string propertyName, int threadCount)
    {
        var freshType = LoadFreshCopy(packageType);
        var property = freshType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException(freshType.FullName + " has no public static property " + propertyName);

        var values = new object?[threadCount];
        using var ready = new CountdownEvent(threadCount);
        using var start = new ManualResetEventSlim(false);

        // One task per thread; the long-running option gives each task its own thread, so that all of them can wait for
        // the start signal at the same time. The tasks record any failure themselves, so no catch clause is needed.
        var tasks = new Task[threadCount];
        for (var i = 0; i < threadCount; i++)
        {
            var index = i;
            tasks[i] = Task.Factory.StartNew(
                () =>
                {
                    ready.Signal();
                    start.Wait();
                    values[index] = property.GetValue(null);
                },
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        // Release all threads together once each of them is running
        ready.Wait();
        start.Set();

        try
        {
            Task.WaitAll(tasks);
        }
        catch (AggregateException ex)
        {
            throw new InvalidOperationException("A thread failed to read " + propertyName, ex.Flatten());
        }

        return new FirstAccessResult(freshType, values);
    }

    /// <summary>
    ///     Loads a second copy of the assembly of a type and returns the type of that copy.
    /// </summary>
    /// <param name="packageType">The type whose assembly is copied.</param>
    /// <returns>The type of the fresh copy of the assembly.</returns>
    private static Type LoadFreshCopy(Type packageType)
    {
        var path = packageType.Assembly.Location;
#if NET
        var context = new AssemblyLoadContext("first-access-" + Guid.NewGuid().ToString("N"));
        using var stream = File.OpenRead(path);
        var assembly = context.LoadFromStream(stream);
#else
        var assembly = Assembly.Load(File.ReadAllBytes(path));
#endif
        return assembly.GetType(packageType.FullName!, throwOnError: true)!;
    }
}
