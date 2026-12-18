# TrayDeck

A small Windows tray app (WinForms, .NET 10) for quick access to shortcuts. It has no main window:
left-clicking the tray icon opens a dark pop-up (the "deck") above the tray. The **+** button adds to
the folder that is open in the deck:

- **Folder**: a folder inside the deck, not one on the PC. Clicking it shows its contents.
- **File**: a file on the PC. Clicking its tile opens or runs it.

The tray icon's right-click menu has an **Open on hover** option (off by default), saved in
`settings.json` next to the deck.

The deck is saved in `%APPDATA%\TrayDeck\deck.json` (set in `appsettings.json`). Tiles are reordered by
dragging, within the open folder only. Right-clicking a tile
offers **Delete**, which removes it from the deck but never touches files on the PC; only a folder that
is not empty asks for confirmation. Renaming tiles is not implemented yet.

## Commands

- Run: `dotnet run` (exit the running copy from the tray first; only one instance is allowed)
- Build: `dotnet build`
- Single .exe: see `README.txt`

There are no automated tests.

## Settings

- `appsettings.json` (class `AppSettings`): app name, file paths and hover delays. Read at startup, never
  written by the app. Put new configurable values here, not in code. It must stay next to the .exe;
  without it the defaults in `AppSettings` apply, so keep the two in line.
- `settings.json` (class `UserSettings`): what the user chooses in the app.

## Folder rules

Always put new types in the matching folder, with a matching namespace:

| Type       | Folder        | Namespace             |
|------------|---------------|-----------------------|
| Enums      | `Enums/`      | `TrayDeck.Enums`      |
| Extensions | `Extensions/` | `TrayDeck.Extensions` |
| Forms      | `Forms/`      | `TrayDeck.Forms`      |
| Models     | `Models/`     | `TrayDeck.Models`     |

Create the folder if it does not exist yet.
Other classes stay in the project root.

## How it fits together

- `Program.cs`: entry point, single-instance check and loading of `appsettings.json`.
- `TrayContext.cs`: owns the tray icon, its right-click menu, the hover timer and the pop-up.
- `JsonStore.cs`: loads and saves the deck and the settings. An unreadable file is kept as `*.bad`.
- `ShellIcons.cs`: the Explorer icons shown on the tiles.
- `Models/Item.cs`: abstract parent of every tile, with `Name` and `Order` (position in its own folder).
  Its JSON attributes define the `Kind` names in `deck.json`; saved decks depend on them.
- `Models/Folder.cs`: an `Item` with a list of items, which may include other folders.
- `Models/Shortcut.cs`: an `Item` with the path of a file. WinForms also has a `Shortcut` type, so
  `TrayDeck.csproj` has an alias that makes the name always mean ours.
- `Models/AppSettings.cs`, `Models/UserSettings.cs`: see Settings.
- `Forms/FlyoutForm.cs`: the pop-up. It hides when it loses focus, so open every dialog through
  `WithDialog`, which keeps it open. Our own dialogs also need `TopMost = true`, or they open behind it.
  When opened by hover (`Peek`) it must not take the focus: do not set `TopMost` on this form, which does. It then
  closes when the pointer leaves, until the user clicks in it or on the tray icon.
  A row always has `TilesPerRow` tiles; `DragTile` relies on that and on all tiles having the same
  size, so keep them in line with the sizes in `LayoutControls`.
- `Forms/FolderNameForm.cs`: asks for the name of a new deck folder.
- `Enums/ItemKind.cs`: what the user can add. The + menu shows one option per enum value, in order.
  It is not saved. A new value also needs a label in `GetLabel` (`Extensions/ItemKindExtensions.cs`), a
  class that inherits `Item` and is registered there with `JsonDerivedType`, a case in `CreateItem` and
  `OpenItem` (both in `FlyoutForm`), and an icon in `ShellIcons`.
