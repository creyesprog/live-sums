# Live Sums

A Windows desktop calculator (C#, WPF, .NET 10) where every calculation is a line on graph paper. Results can be linked into other lines, and changing a number updates every line built on it. The app was previously called Threadline.

## Commands

```powershell
dotnet build C:\3-Apps\threadline\LiveSums.csproj
dotnet test C:\3-Apps\threadline\tests\LiveSums.Tests
dotnet publish C:\3-Apps\threadline\LiveSums.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o C:\3-Apps\threadline\publish
```

- `nuget.config` (here and in the test project) uses only nuget.org. The machine-wide config has private Azure DevOps feeds that need a login.
- Set `LIVESUMS_DATA_DIR` to run the app against a throwaway save folder. The real sheet is `%AppData%\LiveSums\sheet.json`. Never delete or overwrite it while testing.
- On launch, `SheetStore.MigrateLegacy()` copies `%AppData%\Threadline\sheet.json` (the save file from before the rename) into the new folder once. It never overwrites an existing Live Sums sheet and never deletes the old file. It's off when `LIVESUMS_DATA_DIR` is set.
- The project folder is still named `threadline`. It wasn't renamed because Claude Code sessions run inside it.
- `web/` holds the original browser prototype. It isn't part of the app and still uses the old name.
- Don't drive the real app with synthetic mouse or keyboard input (SendKeys, mouse_event). If the window isn't in front, the input goes to whatever window is. Use the off-screen window tests in `tests/` instead.
- Edit source files with UTF-8-safe tools. The code uses `×`, `÷`, `−` and `·`, and Windows PowerShell 5.1's `Get-Content`/`Set-Content` corrupt them.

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

`tests/LiveSums.Tests/Architecture/ArchitectureTests.cs` enforces these rules: the layers, sibling imports, segments, and namespace matching. A violation fails the build's tests.

## Testing

- **Tests should be added for every feature.**
- **Positive and negative unit tests should be added for every feature.**
  - Positive tests check what the feature does when used as intended.
  - Negative tests check refusals, missing lines, invalid input, edge cases, and that nothing changes (and no undo step is added) when an action is refused.
- **Test layout.** Tests mirror the app's layers under `tests/LiveSums.Tests/`. Each feature has `Features/<Feature>Tests.cs` containing `public class <Feature>Tests` with nested `public class Positive` and `public class Negative`. Use the same shape for widgets, entities, pages and shared code.
- **Enforcement.** `ArchitectureTests` fails if any feature folder lacks a `<Feature>Tests` class, its test file, or at least one test in both `Positive` and `Negative`.
- **Save folder.** Tests save to a temp folder (set in `TestSetup.cs`) and never touch the real sheet.
- **UI tests.** These open the real window off-screen on one shared STA thread (`Ui.Thread.Run`) and press buttons through code. They never send real input and never use the real clipboard.
- **Running tests.** Run `dotnet test` before saying work is done, and report failures with their output.
