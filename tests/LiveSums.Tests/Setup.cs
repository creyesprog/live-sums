using System.Runtime.CompilerServices;
using LiveSums.Tests.Support;
using Xunit;

// Tests share SheetStore's folder setting and one WPF thread, so run them one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace LiveSums.Tests;

static class Setup
{
    /// <summary>Runs before any test in this project: saving goes to a temp folder, never your real sheet.</summary>
    [ModuleInitializer]
    internal static void Init() => TestFolders.Redirect();
}
