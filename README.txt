TrayDeck - quick access to your files from the tray

Needs the .NET 10 SDK: https://dotnet.microsoft.com/download

Run:     open a terminal in this folder and type   dotnet run
Build a single .exe:
         dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
         The .exe is in bin\Release\net10.0-windows\win-x64\publish
         Keep appsettings.json next to it.

Left-click the tray icon to open or close. Esc or clicking elsewhere closes it.
Use + to add a folder (inside the deck) or a file. Click a tile to open it.
Drag a tile to change the order. Esc while dragging cancels.
Right-click a tile to delete it from the deck. The file itself stays on your PC.
Right-click the icon to exit, or to turn on "Open on hover". If you don't see the icon, check the ^ overflow arrow.

appsettings.json holds the app name, where the data is saved and the hover delays.
Restart the app after changing it. In paths, write \\ instead of \.
