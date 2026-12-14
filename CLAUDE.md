# Live Sums

A Windows desktop calculator (C#, WPF, .NET 10) where every calculation is a line on graph paper. Results can be linked into other lines, and changing a number updates every line built on it. The app was previously called Threadline.

## Commands

```powershell
dotnet build C:\3-Apps\live-sums\LiveSums.csproj
dotnet test C:\3-Apps\live-sums\tests\LiveSums.Tests
dotnet test C:\3-Apps\live-sums\tests\LiveSums.Tests --filter FullyQualifiedName~LiveSums.Tests.Unit
dotnet test C:\3-Apps\live-sums\tests\LiveSums.Tests --filter FullyQualifiedName~LiveSums.Tests.Integration
dotnet test C:\3-Apps\live-sums\tests\LiveSums.Tests --filter FullyQualifiedName~LiveSums.Tests.Behavioral
dotnet publish C:\3-Apps\live-sums\LiveSums.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o C:\3-Apps\live-sums\publish
```

- `nuget.config` uses only nuget.org, and covers the test project too. The machine-wide config has private Azure DevOps feeds that need a login.
- Set `LIVESUMS_DATA_DIR` to run the app against a throwaway save folder. The real sheet is `%AppData%\LiveSums\sheet.json`. Never delete or overwrite it while testing.
- On launch, `SheetStore.MigrateLegacy()` copies `%AppData%\Threadline\sheet.json` (the save file from before the rename) into the new folder once. It never overwrites an existing Live Sums sheet and never deletes the old file. It's off when `LIVESUMS_DATA_DIR` is set.
- **Never save over a sheet that couldn't be opened.** `SheetStore.Load()` returns a `LoadResult`: it retries a file in use for about a second, and copies a damaged one to `sheet.damaged-<time>.json`. When `CanSave` is false (still in use, or damaged with no copy made), the window saves nothing for that run. `SheetNotice` holds the messages.
- `SheetStore.Save()` writes `sheet.json.tmp` and swaps it in, so a save cut short leaves the old sheet whole. Don't write to `sheet.json` directly.
- `web/` holds the original browser prototype. It isn't part of the app and still uses the old name.
- Don't drive the real app with synthetic mouse or keyboard input (SendKeys, mouse_event). If the window isn't in front, the input goes to whatever window is. Use the off-screen window tests in `tests/` instead.
- Edit source files with UTF-8-safe tools. The code uses `×`, `÷`, `−` and `·`, and Windows PowerShell 5.1's `Get-Content`/`Set-Content` corrupt them.

## Keep the README up to date

`README.md` is the user guide; this file is for developers. When a change affects anything the README describes, update the README in the same commit.

- **Update it when these change:** what the app does, keys and shortcuts, button or on-screen names, how results and percentages work, where the sheet is saved, known limits, requirements, or the build, publish and test commands.
- **Leave it alone** for refactors, test-only changes and anything else a user wouldn't notice.
- **Write it for users.** Say what they can do and what happens, in plain words. Class names, architecture and testing rules belong in this file.
- **Check it against the code.** Keys are in `Widgets/Keypad/Model/KeyMap.cs`, and on-screen text is in `CalculatorWindow.xaml`, `SheetCanvasView.cs` and `SheetNotice.cs`. Remove what is no longer true as well as adding what is new.

## Folder conventions

```
live-sums/
  LiveSums.csproj            the app project (its code lives in the layer folders beside it)
  App/ Pages/ Widgets/       app code, by Feature-Sliced Design layer (see Architecture)
  Features/ Entities/ Shared/
  tests/
    LiveSums.Tests/          the one test project
      LiveSums.Tests.csproj
      Setup.cs
      Unit/ Integration/ Behavioral/ Support/
  web/                       browser prototype, not part of the build
  publish/ bin/ obj/         build output, git-ignored
  README.md  CLAUDE.md  nuget.config  .gitignore  .gitattributes
```

- **One folder per project, named after the project.** The `.csproj` sits inside its folder with the same name, for example `tests/LiveSums.Tests/LiveSums.Tests.csproj`. This is the usual .NET layout, and it leaves room for more projects.
- **New projects go next to their kind.** A new test project goes in `tests/<Name>/`, for example `tests/LiveSums.Benchmarks/`. Don't add projects at the root: the app's `.csproj` is the only one there, and adding another would make plain `dotnet build` in the root ambiguous.
- **There is a single test project.** Unit, integration and behavioral tests are folders inside it, not separate projects.
- **Project and folder names are PascalCase.** For example `LiveSums.Tests`, `Features/MoveIntoFormula`, `Widgets/SheetCanvas`. The exception is the repository folder itself, which uses lowercase kebab-case (`live-sums`).
- **One main type per file, and the file is named after it.** For example `LinkResult.cs` holds `LinkResult`, and `SheetCanvasView.cs` holds `SheetCanvasView`. Small related types may share the file of the type they serve, like `EditState` in `SheetSession.cs` or `KeyDef` in `KeyLayout.cs`.
- **Namespaces follow folders.** In the app, the namespace is `LiveSums.` plus the folder path (the App layer uses `LiveSums`). In the tests it's `LiveSums.Tests.<Unit|Integration|Behavioral|Support>`.
- **Test files mirror what they test:**
  - Within each test folder, follow the app's layers, for example `Unit/Features/LinkResultTests.cs` and `Integration/Widgets/SheetCanvas/SheetCanvasViewTests.cs`.
  - Name test files `<Thing>Tests.cs`. Tests of a WPF view use the view's name, for example `SheetCanvasViewTests`.
  - Name behavioral scenario files `<Story>Behavior.cs` and put them in `Behavioral/Scenarios/`.
- **Build output is never committed.** `bin/`, `obj/`, `publish/`, IDE folders and `TestResults/` are in `.gitignore`. Rebuild the exe with the publish command instead of checking it in.
- **One `nuget.config` at the root.** It covers every project below it, so don't add copies inside project folders.

## Architecture: Feature-Sliced Design

The code follows [Feature-Sliced Design](https://feature-sliced.design). The top-level folders are layers. From highest to lowest:

| Layer | Folder | What goes there | Slices |
|---|---|---|---|
| App | `App/` | Startup, theme, opening the first page | none |
| Pages | `Pages/<Page>/` | A full screen that puts widgets together and routes input | `Calculator` |
| Widgets | `Widgets/<Widget>/` | Self-contained UI blocks that combine features | `SheetCanvas`, `Keypad`, `Readout`, `Toast` |
| Features | `Features/<Feature>/` | One user action each, with its rules | `TypeExpression`, `EditNumber`, `LinkResult`, `SelectLine`, `DeleteLine`, `LabelLine`, `MoveLine`, `MoveIntoFormula`, `ClearSheet`, `DismissExample`, `Undo`, `CopyResult` |
| Entities | `Entities/<Entity>/` | Domain data and logic | `Worksheet` (tokens, lines, sheet, session, evaluation, saving) |
| Shared | `Shared/` | Reusable code with no knowledge of the app | segments only: `Config`, `Lib`, `Ui` |

### Rules

1. **Import only from lower layers.** A layer may use the layers below it, never the ones above. For example, a feature may use `Entities` and `Shared`, but not `Widgets` or `Pages`.
2. **Slices on the same layer never import each other.** A feature never uses another feature, and a widget never uses another widget. When two features need to work together, combine them in a higher layer: a widget's `Model` (for example `Widgets/SheetCanvas/Model/CanvasActions.cs`) or a page's `Model` (for example `Pages/Calculator/Model/KeyRouter.cs`).
3. **Files inside a slice go in a segment folder:**
   - `Ui`: WPF views and windows
   - `Model`: logic and state
   - `Lib`: helpers
   - `Api`: storage and I/O
   - `Config`: constants

   Segments of the same slice may use each other.
4. **Namespaces match folders.** For example, `Features/LinkResult/Model/LinkResult.cs` uses `namespace LiveSums.Features.LinkResult.Model;`. The App layer is the one exception and uses `namespace LiveSums;`.
5. **Features are UI-free static classes** that act on `SheetSession`. They return a message string or a bool when the user needs to be told something, for example `(bool Moved, string Message)`. They never show UI themselves.
6. **Where new code goes:**
   - A new user action becomes a new `Features/<Action>/Model/<Action>.cs`.
   - A new on-screen block becomes `Widgets/<Name>/Ui/<Name>View.cs`, with a `Model/` segment for any logic.
   - Domain changes go in `Entities/Worksheet`.

`tests/LiveSums.Tests/Unit/Architecture/ArchitectureTests.cs` enforces these rules: the layers, sibling imports, segments, and namespace matching. A violation fails the build's tests.

## Testing

- **Tests should be added for every feature.**
- **Positive and negative unit tests should be added for every feature.**
  - Positive tests check what the feature does when used as intended.
  - Negative tests check refusals, missing lines, invalid input, edge cases, and that nothing changes (and no undo step is added) when an action is refused.
### Kinds of tests

There is one test project, `tests/LiveSums.Tests/LiveSums.Tests.csproj`, organised into folders. Each folder has its own namespace, so each kind can be run on its own (see Commands).

| Folder | Namespace | What goes there | Rules |
|---|---|---|---|
| `Unit/` | `LiveSums.Tests.Unit` | Pure logic: features, entities, shared code, widget and page models, architecture checks | Never opens a window or touches the disk (no `Ui.Thread`, `Ui.Open`, `SheetStore.Save`/`Load`, `File.*`, `Directory.*`) |
| `Integration/` | `LiveSums.Tests.Integration` | Real parts working together: saving to disk, WPF views rendering, the window's wiring, app startup | Uses temp folders and off-screen windows |
| `Behavioral/` | `LiveSums.Tests.Behavioral` | User scenarios in `Scenarios/`, named `Given_…_When_…_Then_…`, one `<Story>Behavior` class per user story | Acts and checks only through `Behavioral/Driver/CalculatorDriver.cs` (no `Ui.*`, `.Session`, or `LiveSums.Features.*`). Setting up saved files in the "Given" step is allowed. |
| `Support/` | `LiveSums.Tests.Support` | Shared builders (`S`), `TestFolders`, and the WPF test thread (`Ui`) | No tests |

- **Layout.** Inside each folder, tests mirror the app's layers. For example, the feature tests are `Unit/Features/<Feature>Tests.cs`, containing `public class <Feature>Tests` with nested `public class Positive` and `public class Negative`. Use the same Positive/Negative shape everywhere, including the behavioral `<Story>Behavior` classes.
- **New features.** A new feature needs unit tests in `Unit/Features/`. If it adds something the user does on screen, it also needs a behavioral scenario, which means adding a driver method for that step.
- **Enforcement.** `ArchitectureTests` fails if:
  - a feature lacks its `Unit/Features/<Feature>Tests.cs` file, its `<Feature>Tests` class, or at least one test in both `Positive` and `Negative`
  - a behavior lacks positive or negative scenarios
  - a test file is outside the four folders or has the wrong namespace
  - a unit test opens a window or touches the disk
  - a scenario reaches past the driver
- **Save folder.** `Setup.cs` redirects saving to a temp folder before any test runs. Tests never touch the real sheet.
- **UI tests.** Integration and behavioral tests open the real window off-screen on one shared STA thread (`Ui.Thread`) and press buttons through code. They never send real input and never use the real clipboard. Dragging is tested through `SheetCanvasView.DragOnto`, which runs the same drop code as a real mouse drag.
- **Running tests.** Run `dotnet test` before saying work is done, and report failures with their output.
