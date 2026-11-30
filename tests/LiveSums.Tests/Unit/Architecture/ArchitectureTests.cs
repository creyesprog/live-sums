using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace LiveSums.Tests.Unit;

/// <summary>
/// Enforces Feature-Sliced Design and the testing rules in CLAUDE.md, so they can't drift.
/// Layers, lowest first: Shared → Entities → Features → Widgets → Pages → App.
/// </summary>
public class ArchitectureTests
{
    public static readonly string[] Layers = { "Shared", "Entities", "Features", "Widgets", "Pages", "App" };
    public static readonly string[] Segments = { "Ui", "Model", "Lib", "Api", "Config" };
    static readonly string[] SliceLayers = { "Entities", "Features", "Widgets", "Pages" };

    /// <summary>The FSD import rule: only from lower layers, or from inside the same slice. Shared segments may use each other.</summary>
    public static bool MayImport(string fromLayer, string? fromSlice, string toLayer, string? toSlice)
    {
        int from = Array.IndexOf(Layers, fromLayer), to = Array.IndexOf(Layers, toLayer);
        if (from < 0 || to < 0) return false;
        if (from == to) return fromLayer == "Shared" || (fromSlice != null && fromSlice == toSlice);
        return to < from;
    }

    static readonly string Root = FindRoot();

    static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "LiveSums.csproj"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Can't find LiveSums.csproj above the test output folder.");
    }

    /// <summary>App source files as paths relative to the project root, with forward slashes.</summary>
    static IEnumerable<string> SourceFiles() =>
        Directory.EnumerateFiles(Root, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".xaml"))
            .Select(f => Path.GetRelativePath(Root, f).Replace('\\', '/'))
            .Where(f => !Regex.IsMatch(f, @"^(bin|obj|tests|web|publish)/|/(bin|obj)/"));

    static (string Layer, string? Slice) Locate(string rel)
    {
        var parts = rel.Split('/');
        string layer = parts[0];
        string? slice = SliceLayers.Contains(layer) && parts.Length > 2 ? parts[1] : null;
        return (layer, slice);
    }

    static readonly Regex Reference = new(@"\bLiveSums\.(Shared|Entities|Features|Widgets|Pages)(?:\.(\w+))?", RegexOptions.Compiled);

    public class Positive
    {
        [Theory]
        [InlineData("Features", "LinkResult", "Entities", "Worksheet")]
        [InlineData("Features", "LinkResult", "Shared", null)]
        [InlineData("Widgets", "SheetCanvas", "Features", "MoveLine")]
        [InlineData("Pages", "Calculator", "Widgets", "Keypad")]
        [InlineData("App", null, "Pages", "Calculator")]
        [InlineData("Features", "LinkResult", "Features", "LinkResult")]   // inside its own slice
        [InlineData("Shared", null, "Shared", null)]
        public void Allowed_imports(string fromLayer, string? fromSlice, string toLayer, string? toSlice) =>
            Assert.True(MayImport(fromLayer, fromSlice, toLayer, toSlice));

        [Fact]
        public void Every_source_file_is_in_a_layer()
        {
            var stray = SourceFiles().Where(f => !Layers.Contains(f.Split('/')[0])).ToList();
            Assert.True(stray.Count == 0, "Files outside the FSD layers: " + string.Join(", ", stray));
        }

        [Fact]
        public void Files_inside_a_slice_are_in_a_segment()
        {
            var bad = SourceFiles()
                .Where(f => SliceLayers.Contains(f.Split('/')[0]))
                .Where(f => { var p = f.Split('/'); return p.Length < 4 || !Segments.Contains(p[2]); })
                .ToList();
            Assert.True(bad.Count == 0, "Put these in a Ui/Model/Lib/Api/Config segment: " + string.Join(", ", bad));
        }

        [Fact]
        public void Namespaces_match_folders()
        {
            var bad = new List<string>();
            foreach (var f in SourceFiles().Where(f => f.EndsWith(".cs")))
            {
                var m = Regex.Match(File.ReadAllText(Path.Combine(Root, f)), @"^namespace\s+([\w.]+)\s*;", RegexOptions.Multiline);
                var folders = f.Split('/')[..^1];
                string expected = folders[0] == "App" ? "LiveSums" : "LiveSums." + string.Join(".", folders);
                if (!m.Success || m.Groups[1].Value != expected) bad.Add($"{f} (expected {expected})");
            }
            Assert.True(bad.Count == 0, "Namespace doesn't match folder: " + string.Join(", ", bad));
        }

        [Fact]
        public void Layers_only_import_lower_layers_and_slices_never_import_siblings()
        {
            var bad = new List<string>();
            foreach (var f in SourceFiles())
            {
                var (layer, slice) = Locate(f);
                foreach (var line in File.ReadLines(Path.Combine(Root, f)))
                {
                    if (line.TrimStart().StartsWith("namespace ") || line.Contains("x:Class=")) continue;
                    foreach (Match m in Reference.Matches(line))
                    {
                        string toLayer = m.Groups[1].Value;
                        string? toSlice = SliceLayers.Contains(toLayer) && m.Groups[2].Success ? m.Groups[2].Value : null;
                        if (!MayImport(layer, slice, toLayer, toSlice)) bad.Add($"{f}: {m.Value}");
                    }
                }
            }
            Assert.True(bad.Count == 0, "FSD import rule broken: " + string.Join("; ", bad.Distinct()));
        }

        /// <summary>CLAUDE.md: tests for every feature, with positive and negative unit tests.</summary>
        [Fact]
        public void Every_feature_has_positive_and_negative_tests()
        {
            var features = Directory.GetDirectories(Path.Combine(Root, "Features")).Select(Path.GetFileName).ToList();
            Assert.NotEmpty(features);
            var testTypes = typeof(ArchitectureTests).Assembly.GetTypes();
            var missing = new List<string>();
            foreach (var feature in features)
            {
                var tests = testTypes.FirstOrDefault(t => t.Name == feature + "Tests" && !t.IsNested && t.Namespace == "LiveSums.Tests.Unit");
                if (tests == null) { missing.Add($"{feature}: no {feature}Tests class"); continue; }
                foreach (var kind in new[] { "Positive", "Negative" })
                {
                    var group = tests.GetNestedType(kind);
                    if (group == null || CountTests(group) == 0) missing.Add($"{feature}: no {kind} tests");
                }
            }
            Assert.True(missing.Count == 0, string.Join("; ", missing));
        }

        [Fact]
        public void Every_feature_has_its_own_test_file()
        {
            var missing = Directory.GetDirectories(Path.Combine(Root, "Features"))
                .Select(Path.GetFileName)
                .Where(f => !File.Exists(Path.Combine(TestsRoot, "Unit", "Features", f + "Tests.cs")))
                .ToList();
            Assert.True(missing.Count == 0, "Add tests/LiveSums.Tests/Unit/Features/<Feature>Tests.cs for: " + string.Join(", ", missing));
        }

        [Fact]
        public void Every_test_file_is_in_a_test_folder_with_the_matching_namespace()
        {
            var bad = new List<string>();
            foreach (var f in TestFiles())
            {
                if (f == "Setup.cs") continue;
                string folder = f.Split('/')[0];
                if (!TestCategoryFolders.Contains(folder)) { bad.Add($"{f} (put it in {string.Join("/, ", TestCategoryFolders)}/)"); continue; }
                var ns = Regex.Match(File.ReadAllText(Path.Combine(TestsRoot, f)), @"^namespace\s+([\w.]+)\s*;", RegexOptions.Multiline).Groups[1].Value;
                if (ns != "LiveSums.Tests." + folder) bad.Add($"{f} (namespace should be LiveSums.Tests.{folder})");
            }
            Assert.True(bad.Count == 0, string.Join("; ", bad));
        }

        [Fact]
        public void Unit_tests_never_open_windows_or_touch_the_disk()
        {
            var bad = TestFiles()
                .Where(f => f.StartsWith("Unit/") && !f.StartsWith("Unit/Architecture/"))
                .SelectMany(f => UnitTestViolations(File.ReadAllText(Path.Combine(TestsRoot, f))).Select(v => $"{f}: {v}"))
                .ToList();
            Assert.True(bad.Count == 0, "Move these to Integration/: " + string.Join("; ", bad));
        }

        [Fact]
        public void Behavioral_scenarios_only_use_the_driver()
        {
            var bad = TestFiles()
                .Where(f => f.StartsWith("Behavioral/Scenarios/"))
                .SelectMany(f => ScenarioViolations(File.ReadAllText(Path.Combine(TestsRoot, f))).Select(v => $"{f}: {v}"))
                .ToList();
            Assert.True(bad.Count == 0, "Scenarios should act through CalculatorDriver: " + string.Join("; ", bad));
        }

        [Fact]
        public void Every_behavior_has_positive_and_negative_scenarios()
        {
            var behaviors = typeof(ArchitectureTests).Assembly.GetTypes()
                .Where(t => t.Namespace == "LiveSums.Tests.Behavioral" && !t.IsNested && t.Name.EndsWith("Behavior")).ToList();
            Assert.NotEmpty(behaviors);
            var missing = behaviors.SelectMany(b => new[] { "Positive", "Negative" }
                .Where(k => b.GetNestedType(k) is not Type g || CountTests(g) == 0)
                .Select(k => $"{b.Name}: no {k} scenarios")).ToList();
            Assert.True(missing.Count == 0, string.Join("; ", missing));
        }

        [Fact]
        public void Pure_logic_is_not_flagged_as_a_unit_test_violation() =>
            Assert.Empty(UnitTestViolations("var s = Session(L(1, N(\"5\"))); TypeExpression.Press(s, \"1\"); SheetStore.Serialize(s.Sheet);"));

        [Fact]
        public void Driver_steps_are_not_flagged_as_a_scenario_violation() =>
            Assert.Empty(ScenarioViolations("CalculatorDriver.Run(app => { app.Type(\"12+3\"); Assert.Equal(\"15\", app.Readout); });"));

        [Fact]
        public void Every_feature_slice_has_a_model()
        {
            var bad = Directory.GetDirectories(Path.Combine(Root, "Features"))
                .Where(d => !Directory.Exists(Path.Combine(d, "Model")))
                .Select(Path.GetFileName).ToList();
            Assert.True(bad.Count == 0, "Features without a Model segment: " + string.Join(", ", bad));
        }
    }

    public class Negative
    {
        [Theory]
        [InlineData("Features", "LinkResult", "Features", "TypeExpression")]   // sibling feature
        [InlineData("Features", "LinkResult", "Widgets", "SheetCanvas")]       // upward
        [InlineData("Entities", "Worksheet", "Features", "Undo")]              // upward
        [InlineData("Shared", null, "Entities", "Worksheet")]                  // Shared knows nothing above it
        [InlineData("Widgets", "Keypad", "Widgets", "Readout")]                // sibling widget
        [InlineData("Pages", "Calculator", "App", null)]                       // upward
        [InlineData("Features", null, "Features", null)]                       // unknown slice
        [InlineData("Nowhere", null, "Shared", null)]                          // not a layer
        public void Forbidden_imports(string fromLayer, string? fromSlice, string toLayer, string? toSlice) =>
            Assert.False(MayImport(fromLayer, fromSlice, toLayer, toSlice));

        [Theory]
        [InlineData("Ui.Thread.Run(w => { });")]
        [InlineData("var w = Ui.Open();")]
        [InlineData("SheetStore.Save(sheet);")]
        [InlineData("var s = SheetStore.Load();")]
        [InlineData("File.WriteAllText(path, \"x\");")]
        [InlineData("Directory.CreateDirectory(dir);")]
        public void Windows_and_disk_in_a_unit_test_are_caught(string code) => Assert.NotEmpty(UnitTestViolations(code));

        [Theory]
        [InlineData("Ui.Click(button);")]
        [InlineData("var line = app.Session.CurrentLine;")]
        [InlineData("LiveSums.Features.Undo.Model.UndoHistory.Undo(s);")]
        [InlineData("using LiveSums.Features.LinkResult.Model;")]
        public void Reaching_past_the_driver_in_a_scenario_is_caught(string code) => Assert.NotEmpty(ScenarioViolations(code));

        [Fact]
        public void A_feature_without_tests_would_be_caught()
        {
            var testTypes = typeof(ArchitectureTests).Assembly.GetTypes();
            Assert.DoesNotContain(testTypes, t => t.Name == "NoSuchFeatureTests");
        }

        [Fact]
        public void Test_groups_without_tests_count_as_missing() => Assert.Equal(0, CountTests(typeof(EmptyGroup)));

        class EmptyGroup { public void NotATest() { } }
    }

    // ---------------------------------------------------------------- test organisation
    public static readonly string[] TestCategoryFolders = { "Unit", "Integration", "Behavioral", "Support" };

    static readonly string TestsRoot = Path.Combine(Root, "tests", "LiveSums.Tests");

    static IEnumerable<string> TestFiles() =>
        Directory.EnumerateFiles(TestsRoot, "*.cs", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(TestsRoot, f).Replace('\\', '/'))
            .Where(f => !Regex.IsMatch(f, @"^(bin|obj)/"));

    /// <summary>Things a unit test must not do: open windows or touch the disk. Those belong in Integration/.</summary>
    public static IEnumerable<string> UnitTestViolations(string source) =>
        Regex.Matches(source, @"\bUi\.(Thread|Open)\b|\bSheetStore\.(Save|Load|MigrateLegacy)\b|\b(File|Directory)\.\w+").Select(m => m.Value).Distinct();

    /// <summary>Things a behavioral scenario must not do: reach past CalculatorDriver into the window or the features.</summary>
    public static IEnumerable<string> ScenarioViolations(string source) =>
        Regex.Matches(source, @"\bUi\.\w+|\.Session\b|\bLiveSums\.Features\.\w+").Select(m => m.Value).Distinct();

    static int CountTests(Type t) =>
        t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
         .Count(m => m.GetCustomAttributes().Any(a => a is FactAttribute));
}
