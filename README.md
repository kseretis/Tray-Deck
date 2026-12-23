# TrayDeck

TrayDeck is a Windows system tray launcher for your files, apps, and folders. Keep the shortcuts you use together in a compact pop-up deck, then open them with a click.

<img src="screenshots/traydeck-1-vertical.png" alt="TrayDeck showing a collection of app and command shortcuts" width="320">

## Features

- Launch files, applications, and folders from the system tray.
- Add a shortcut with the **+** button.
- Drag tiles to reorder them.
- Remove a shortcut from its right-click menu.
- Choose whether TrayDeck opens when you sign in to Windows.
- Open or close the deck by left-clicking the tray icon.

## Requirements

- Windows 10 or later
- .NET 10 SDK (to run from source)

## Download

Download the latest TrayDeck `.exe` from [GitHub Releases](https://github.com/kseretis/Tray-Deck/releases/latest).

## Run from source

From the project folder, run:

```powershell
dotnet run
```

## Use TrayDeck

1. Left-click the TrayDeck icon in the system tray to open or close the deck.
2. Click **+** to add a file or folder.
3. Click a tile to open its item, or drag tiles to change their order.
4. Right-click a tile to remove its shortcut.
5. Select the **Settings** button beside **+** to change **Open on hover** or **Start with Windows**.
6. Right-click the tray icon and choose **Exit** to close TrayDeck.
