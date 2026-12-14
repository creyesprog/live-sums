# Live Sums

A Windows calculator where every calculation stays on the page as a line on graph paper. Use one line's result in another, and when you change a number, every line built on it updates.

For example, with these lines:

```
HOURLY RATE       48
HOURS PER WEEK    37.5
WEEKLY PAY        48 × 37.5 = 1,800
```

change 48 to 50 and weekly pay becomes 1,875, along with anything that uses it.

## Getting started

Live Sums runs on 64-bit Windows. To build it you need the [.NET 10 SDK](https://dotnet.microsoft.com/download). In the project folder, run:

```powershell
dotnet run --project LiveSums.csproj
```

To make a single `LiveSums.exe` that runs without .NET installed:

```powershell
dotnet publish LiveSums.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

The app is then `publish\LiveSums.exe`.

The first time you open Live Sums, it shows an example: a salary breakdown. Click **48**, type another hourly rate, and watch the lines below it follow. **Keep it** keeps the example as your own sheet, and **Start blank** gives you an empty one.

## Using it

### Type a calculation

Type a number to start a line. The result shows as you type, and **=** or Enter finishes the line.

- If you type an operator right after finishing a line, such as `+ 4`, a new line continues from that result.
- A new line goes below the others. To put it somewhere else, click empty paper first. If you are in the middle of a line, the first click finishes it and the second chooses the spot.
- Click a finished line to carry on typing at its end.

### Reuse a result

Click a line's result while you are typing another line to use it there. With nothing selected, clicking a result starts a new line from it. A thread joins the result to each place it is used.

A line can't use a result that is built on that same line. Live Sums refuses and tells you why.

### Change a number

Click any number on the paper and type a new one, then press **=**. Every line built on it updates.

While you are typing a line, clicking a line that is only a number uses that number instead of changing it. Press Esc first if you want to change it.

### Arrange the paper

- **Label a line:** click it, then type in *Add a label* (up to 60 characters).
- **Move a line:** drag the dots on its left.
- **Put a line inside another:** drop it onto that line. It replaces the links to it, or is added with **+** if there were none. Formulas go in brackets.
- **Copy a result:** click the line, then **Copy result**. It copies a plain number, such as `570000`.
- **Delete a line:** click it, then **Delete line**.
- **Clear everything:** click **Clear sheet** twice.

When a line is deleted or moved into another, any other lines that used it keep its last value as an ordinary number.

**Undo** goes back up to 150 steps, including after clearing the sheet. Closing the app clears the undo history.

### Percentages

| You type | Result | Meaning |
|---|---|---|
| `200 + 10%` | 220 | adds 10% of 200 |
| `200 − 10%` | 180 | takes off 10% of 200 |
| `200 × 10%` | 20 | 10% of 200 |

## Keyboard

| Key | What it does |
|---|---|
| `0`–`9`, `.` or `,` | Digits and the decimal point |
| `+` `-` `*` (or `x`) `/` | Add, subtract, multiply, divide |
| `^` `%` `(` `)` | Power, percent, brackets |
| Enter or `=` | Finish the line, or the number you are changing |
| Esc | Deselect |
| Backspace | Delete the last thing typed |
| Delete | Empty the line, or set the number you are changing to 0 |
| Ctrl+Z | Undo |

The **±** key, which switches between positive and negative, is only on the on-screen keypad.

## Your sheet

There is no save button: the sheet is saved after every change and is there when you open the app again. It is kept in:

```
%AppData%\LiveSums\sheet.json
```

Copy that file to back it up. If you used the app when it was called Threadline, your old sheet is brought over the first time you open Live Sums.

If the sheet is ever damaged and can't be opened, Live Sums keeps a copy beside it, named `sheet.damaged-` followed by the date and time, and tells you where it is. You then start from the example.

If the sheet can't be opened because another program is using it, Live Sums leaves it alone and warns you that nothing you do will be saved. Close Live Sums and open it again.

## Good to know

- There is one sheet; you can't keep several.
- Results show up to 12 significant digits.
- A comma is typed as a decimal point, not as a thousands separator.
- Dividing by zero shows **Error**, and so does every line that uses that result.
- Live Sums follows the Windows light or dark setting it finds when it opens. Reopen it after changing the setting.

## For developers

Live Sums is written in C# with WPF. Run the tests with:

```powershell
dotnet test tests\LiveSums.Tests
```

[CLAUDE.md](CLAUDE.md) covers the architecture, folder conventions and testing rules.
