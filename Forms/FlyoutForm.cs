using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using TrayDeck.Enums;
using TrayDeck.Extensions;
using TrayDeck.Models;

namespace TrayDeck.Forms;

/// <summary>The borderless pop-up shown above the tray.</summary>
internal sealed class FlyoutForm : Form
{
    private static readonly Color Background = Color.FromArgb(32, 32, 32);
    private static readonly Color FooterColor = Color.FromArgb(28, 28, 28);
    private static readonly Color ButtonColor = Color.FromArgb(50, 50, 50);
    private static readonly Color ButtonHover = Color.FromArgb(64, 64, 64);
    private static readonly Color ButtonPressed = Color.FromArgb(40, 40, 40);
    private static readonly Color ButtonEdge = Color.FromArgb(85, 85, 85);
    private static readonly Color MenuHover = Color.FromArgb(36, 36, 36);

    private readonly string _appName;
    private readonly JsonStore<List<Item>> _store;
    private readonly List<Item> _deck;
    private readonly Stack<Folder> _openFolders = new(); // empty = the top level

    private readonly Button _backButton;
    private readonly Label _title;
    private readonly Button _addButton;
    private readonly Button _settingsButton;
    private readonly Panel _footer;
    private readonly ToolTip _toolTip = new();
    private readonly ContextMenuStrip _addMenu;
    private readonly ContextMenuStrip _settingsMenu;
    private readonly ContextMenuStrip _tileMenu;
    private long _hiddenAt;
    private bool _dialogOpen;

    private const int TilesPerRow = 4;
    private Point _pressedAt; // screen position where the mouse button went down on a tile
    private Button? _draggedTile;

    /// <summary>The tiles of the open folder.</summary>
    private readonly FlowLayoutPanel _content;

    private List<Item> CurrentItems => _openFolders.TryPeek(out Folder? folder) ? folder.Items : _deck;

    /// <summary>True while opened by hovering and not used yet. It has no focus then.</summary>
    public bool IsPeeking { get; private set; }

    protected override bool ShowWithoutActivation => IsPeeking;

    // Always on top. Not the TopMost property, because that takes the focus.
    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_TOPMOST = 0x8;
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST;
            return cp;
        }
    }

    public FlyoutForm(string appName, JsonStore<List<Item>> store, UserSettings userSettings,
        Action<bool> setOpenOnHover, Action<bool> setStartWithWindows)
    {
        _appName = appName;
        _store = store;
        _deck = store.Load();
        Renumber(_deck);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Background;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9f);

        _title = new Label
        {
            Font = new Font("Segoe UI Semibold", 11f),
            AutoEllipsis = true,
            UseMnemonic = false
        };

        _backButton = CreateHeaderButton("\u2039", "Back");
        _backButton.Click += (_, _) =>
        {
            _openFolders.Pop();
            ShowCurrentFolder();
        };

        _addButton = CreateAddButton();
        _tileMenu = CreateTileMenu();
        _addMenu = CreateAddMenu();
        _addButton.Click += (_, _) => _addMenu.Show(
            _addButton, new Point(_addButton.Width, _addButton.Height), ToolStripDropDownDirection.BelowLeft);

        _settingsButton = CreateHeaderButton("\u22ee", "Settings");
        _settingsButton.Font = new Font("Segoe UI", 16f);
        _settingsButton.BackColor = Background;
        _settingsButton.FlatAppearance.MouseDownBackColor = ButtonPressed;
        _settingsMenu = CreateMenu();
        _settingsMenu.ShowCheckMargin = true;
        var hoverOption = new ToolStripMenuItem("Open on hover")
        {
            CheckOnClick = true,
            Checked = userSettings.OpenOnHover,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false,
            Size = new Size(LogicalToDeviceUnits(220), LogicalToDeviceUnits(34))
        };
        hoverOption.CheckedChanged += (_, _) => setOpenOnHover(hoverOption.Checked);
        var startupOption = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = userSettings.StartWithWindows,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false,
            Size = new Size(LogicalToDeviceUnits(220), LogicalToDeviceUnits(34))
        };
        startupOption.CheckedChanged += (_, _) => setStartWithWindows(startupOption.Checked);
        _settingsMenu.Items.AddRange([hoverOption, startupOption]);
        _settingsButton.Click += (_, _) => _settingsMenu.Show(
            _settingsButton, new Point(_settingsButton.Width, _settingsButton.Height), ToolStripDropDownDirection.BelowLeft);

        _content = new FlowLayoutPanel { AutoScroll = true };
        _footer = new Panel { BackColor = FooterColor };

        Controls.AddRange([_backButton, _title, _addButton, _settingsButton, _content, _footer]);
        ShowCurrentFolder();
    }

    private Button CreateHeaderButton(string text, string description)
    {
        var button = new Button
        {
            Text = text,
            Font = new Font("Segoe UI", 14f),
            FlatStyle = FlatStyle.Flat,
            BackColor = ButtonColor,
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            AccessibleName = description
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = ButtonHover;
        _toolTip.SetToolTip(button, description);
        return button;
    }

    /// <summary>A dark grey box with a lighter edge and a drawn plus, which stays centred at any scaling.</summary>
    private Button CreateAddButton()
    {
        Button button = CreateHeaderButton("", "New shortcut");
        bool hover = false, pressed = false;
        button.MouseEnter += (_, _) => { hover = true; button.Invalidate(); };
        button.MouseLeave += (_, _) => { hover = false; pressed = false; button.Invalidate(); };
        button.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true;
            button.Invalidate();
        };
        button.MouseUp += (_, _) => { pressed = false; button.Invalidate(); };

        button.Paint += (_, e) =>
        {
            int S(int v) => button.LogicalToDeviceUnits(v);
            Graphics g = e.Graphics;
            g.Clear(ButtonEdge); // the edge, then the box inside it
            int edge = S(2);
            using (var fill = new SolidBrush(pressed ? ButtonPressed : hover ? ButtonHover : ButtonColor))
                g.FillRectangle(fill, edge, edge, button.Width - 2 * edge, button.Height - 2 * edge);

            g.SmoothingMode = SmoothingMode.AntiAlias;

            float centerX = button.Width / 2f, centerY = button.Height / 2f, arm = S(7);
            using var pen = new Pen(Color.White, S(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, centerX - arm, centerY, centerX + arm, centerY);
            g.DrawLine(pen, centerX, centerY - arm, centerX, centerY + arm);
        };
        return button;
    }

    private ContextMenuStrip CreateMenu()
    {
        var menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            BackColor = ButtonColor,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Padding = new Padding(LogicalToDeviceUnits(2)),
            Renderer = new MenuRenderer()
        };
        Padding itemPadding = new(LogicalToDeviceUnits(8), LogicalToDeviceUnits(5),
            LogicalToDeviceUnits(8), LogicalToDeviceUnits(5));
        menu.ItemAdded += (_, e) => e.Item!.Padding = itemPadding;
        return menu;
    }

    /// <summary>The right-click menu, shared by all tiles.</summary>
    private ContextMenuStrip CreateTileMenu()
    {
        Item? item = null;
        ContextMenuStrip menu = CreateMenu();
        menu.Opening += (_, e) =>
        {
            item = menu.SourceControl?.Tag as Item;
            e.Cancel = item is null || _draggedTile is not null;
        };
        menu.Items.Add("Delete", null, (_, _) =>
        {
            if (item is not null) DeleteItem(item);
        });
        return menu;
    }

    /// <summary>Removes the item from the deck. Files on the PC are never touched.</summary>
    private void DeleteItem(Item item)
    {
        if (item is Folder { Items.Count: > 0 } folder && !ConfirmDelete(folder)) return;

        CurrentItems.Remove(item);
        ShowCurrentFolder();
        SaveDeck();
    }

    private bool ConfirmDelete(Folder folder) =>
        WithDialog(() => MessageBox.Show(this,
            $"Delete the folder \"{folder.Name}\" and everything in it?\n\n"
            + "The files themselves stay on your PC.",
            _appName, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2)) == DialogResult.Yes;

    private ContextMenuStrip CreateAddMenu()
    {
        ContextMenuStrip menu = CreateMenu();
        foreach (ItemKind kind in Enum.GetValues<ItemKind>())
            menu.Items.Add(kind.GetLabel(), null, (_, _) => AddItem(kind));
        return menu;
    }

    private void AddItem(ItemKind kind)
    {
        Item? item = WithDialog(() => CreateItem(kind));
        if (item is null || IsDisposed) return; // cancelled, or the app was closed meanwhile

        item.Order = CurrentItems.Count == 0 ? 0 : CurrentItems.Max(i => i.Order) + 1;
        CurrentItems.Add(item);
        ShowCurrentFolder();
        SaveDeck();
    }

    private void SaveDeck()
    {
        try
        {
            _store.Save(_deck);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError($"The deck could not be saved.\n\n{ex.Message}");
        }
    }

    /// <summary>Makes every Order 0, 1, 2... Decks saved before Order existed have only zeros;
    /// OrderBy keeps equal items in place, so those get their current position.</summary>
    private static void Renumber(List<Item> items)
    {
        int order = 0;
        foreach (Item item in items.OrderBy(i => i.Order))
        {
            item.Order = order++;
            if (item is Folder folder) Renumber(folder.Items);
        }
    }

    /// <summary>Asks the user for the details. Returns null if cancelled.</summary>
    private Item? CreateItem(ItemKind kind)
    {
        switch (kind)
        {
            case ItemKind.Folder:
                using (var dialog = new FolderNameForm())
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return null;
                    return new Folder { Name = dialog.FolderName };
                }

            case ItemKind.Shortcut:
                // DereferenceLinks off: a .lnk may hold arguments that its target alone would lose.
                using (var dialog = new OpenFileDialog { Title = "Choose a file", DereferenceLinks = false })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return null;
                    return new Shortcut
                    {
                        Name = Path.GetFileNameWithoutExtension(dialog.FileName),
                        Path = dialog.FileName
                    };
                }

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind cannot be created.");
        }
    }

    private void OpenItem(Item item)
    {
        switch (item)
        {
            case Folder folder:
                _openFolders.Push(folder);
                ShowCurrentFolder();
                break;

            case Shortcut shortcut:
                OpenShortcut(shortcut);
                break;
        }
    }

    private void OpenShortcut(Shortcut shortcut)
    {
        if (!File.Exists(shortcut.Path))
        {
            ShowError($"The file was not found:\n\n{shortcut.Path}");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(shortcut.Path)
            {
                UseShellExecute = true, // opens documents with their default app
                WorkingDirectory = Path.GetDirectoryName(shortcut.Path)
            })?.Dispose();
            Hide();
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // The user answered "No" to the administrator prompt.
        }
        catch (Win32Exception ex)
        {
            ShowError($"{shortcut.Name} could not be opened.\n\n{ex.Message}");
        }
    }

    private void ShowError(string message) =>
        WithDialog(() => MessageBox.Show(this, message, _appName, MessageBoxButtons.OK, MessageBoxIcon.Warning));

    /// <summary>Keeps the pop-up open while a dialog has the focus.</summary>
    private T WithDialog<T>(Func<T> showDialog)
    {
        _dialogOpen = true;
        try { return showDialog(); }
        finally
        {
            _dialogOpen = false;
            if (!IsDisposed) Activate();
        }
    }

    private void ShowCurrentFolder()
    {
        _content.SuspendLayout();
        foreach (Control old in _content.Controls.Cast<Control>().ToArray())
        {
            _toolTip.SetToolTip(old, null);
            old.Dispose(); // also removes it from _content
        }
        foreach (Item item in CurrentItems.OrderBy(i => i.Order))
            _content.Controls.Add(CreateTile(item));
        _content.ResumeLayout();

        bool inFolder = _openFolders.TryPeek(out Folder? folder);
        _title.Text = inFolder ? folder!.Name : _appName;
        _backButton.Visible = inFolder;
        LayoutControls();
    }

    private Button CreateTile(Item item)
    {
        Bitmap? icon = ShellIcons.Get(item);
        var tile = new Button
        {
            AccessibleName = item.Name,
            Tag = item,
            ContextMenuStrip = _tileMenu,
            FlatStyle = FlatStyle.Flat,
            BackColor = Background,
            Cursor = Cursors.Hand
        };
        tile.FlatAppearance.BorderSize = 0;
        tile.FlatAppearance.MouseOverBackColor = ButtonHover;
        _toolTip.SetToolTip(tile, item is Shortcut shortcut ? shortcut.Path : item.Name);

        // Drawn here because a Button lets long names run over its image.
        tile.Paint += (_, e) =>
        {
            int S(int v) => LogicalToDeviceUnits(v);
            if (icon is not null)
                e.Graphics.DrawImage(icon, (tile.Width - S(32)) / 2, S(8), S(32), S(32));
            TextRenderer.DrawText(e.Graphics, item.Name, Font,
                new Rectangle(S(2), S(44), tile.Width - S(4), Font.Height * 2), ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };

        // Later, because opening a folder disposes the tile that is still handling its click.
        tile.Click += (_, _) =>
        {
            if (_draggedTile is null) BeginInvoke(() => OpenItem(item)); // the end of a drag is no click
        };
        tile.MouseDown += (_, _) => _pressedAt = Cursor.Position;
        tile.MouseMove += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) DragTile(tile);
        };
        tile.MouseUp += (_, _) => DropTile();
        tile.Disposed += (_, _) => icon?.Dispose();
        return tile;
    }

    /// <summary>Moves the tile to the place under the pointer; the others make room.</summary>
    private void DragTile(Button tile)
    {
        Point pointer = Cursor.Position;
        if (_draggedTile is null)
        {
            Size distance = SystemInformation.DragSize; // so a shaky click does not become a drag
            if (Math.Abs(pointer.X - _pressedAt.X) < distance.Width
                && Math.Abs(pointer.Y - _pressedAt.Y) < distance.Height) return;

            _draggedTile = tile;
            tile.Cursor = Cursors.SizeAll;
        }

        Point start = _content.DisplayRectangle.Location; // moves when scrolled
        Point position = _content.PointToClient(pointer);
        int column = (position.X - start.X) / (tile.Width + tile.Margin.Horizontal);
        int row = (position.Y - start.Y) / (tile.Height + tile.Margin.Vertical);
        int index = Math.Max(row, 0) * TilesPerRow + Math.Clamp(column, 0, TilesPerRow - 1);
        index = Math.Min(index, _content.Controls.Count - 1);

        if (index == _content.Controls.GetChildIndex(tile)) return;
        _content.Controls.SetChildIndex(tile, index);
        _content.ScrollControlIntoView(tile);
    }

    private void DropTile()
    {
        if (_draggedTile is null) return;
        _draggedTile.Cursor = Cursors.Hand;
        _draggedTile = null;

        bool changed = false;
        for (int i = 0; i < _content.Controls.Count; i++)
        {
            Control tile = _content.Controls[i];
            tile.TabIndex = i;
            var item = (Item)tile.Tag!;
            changed |= item.Order != i;
            item.Order = i;
        }
        if (changed) SaveDeck();
    }

    private void CancelDrag()
    {
        if (_draggedTile is null) return;
        _draggedTile.Capture = false;
        _draggedTile = null;
        BeginInvoke(ShowCurrentFolder); // back to the saved order
    }

    public void Toggle()
    {
        if (_dialogOpen) return;
        if (IsPeeking) { ShowNearTray(); return; } // a click on the icon keeps it open
        if (Visible) { Hide(); return; }

        // Clicking the tray icon while open first deactivates (hides) the pop-up.
        // Without this check the same click would open it again.
        if (Environment.TickCount64 - _hiddenAt < 250) return;

        ShowNearTray();
    }

    public void ShowNearTray()
    {
        if (_dialogOpen) return;
        IsPeeking = false;
        ShowAtTray();
        Activate();
    }

    /// <summary>Opens without taking the focus, so hovering never interrupts typing elsewhere.</summary>
    public void Peek()
    {
        if (Visible) return;
        IsPeeking = true;
        ActiveControl = null; // showing would focus it, and so take the focus
        ShowAtTray();
    }

    private void ShowAtTray()
    {
        _ = Handle; // create the window first so DPI scaling is known
        if (_openFolders.Count > 0)
        {
            _openFolders.Clear(); // always start at the top level
            ShowCurrentFolder();
        }
        LayoutAndPlace();
        Show();
        LayoutAndPlace(); // again, in case the screen has a different scaling
    }

    private void LayoutAndPlace()
    {
        int S(int v) => LogicalToDeviceUnits(v);

        ClientSize = new Size(S(360), S(480));
        LayoutControls();

        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right - Width - S(12), area.Bottom - Height - S(12));
    }

    private void LayoutControls()
    {
        int S(int v) => LogicalToDeviceUnits(v);

        int titleLeft = _openFolders.Count > 0 ? S(24 + 36 + 8) : S(24);
        _backButton.SetBounds(S(24), S(24), S(36), S(32));
        _settingsButton.SetBounds(ClientSize.Width - S(24 + 36), S(24), S(36), S(32));
        _addButton.SetBounds(_settingsButton.Left - S(8 + 36), S(24), S(36), S(32));
        _title.SetBounds(titleLeft, S(30), _addButton.Left - S(8) - titleLeft, S(24));
        _footer.SetBounds(0, ClientSize.Height - S(48), ClientSize.Width, S(48));
        // The tiles fill the space between the margins. The panel itself goes on to the right
        // edge, so a scroll bar fits in the margin and never pushes out the fourth tile.
        _content.SetBounds(S(24), S(72), ClientSize.Width - S(24), _footer.Top - S(80));

        foreach (Control tile in _content.Controls)
        {
            tile.Margin = new Padding(S(2));
            tile.Size = new Size(S(74), S(84)); // (74 + 2 * 2) * TilesPerRow = 360 - 2 * 24
        }
    }

    // A click inside ends the peek. The Activated event cannot be used for this: WinForms
    // also raises it on the first show, when the focus is still in another app.
    protected override void WndProc(ref Message m)
    {
        const int WM_MOUSEACTIVATE = 0x21;
        if (m.Msg == WM_MOUSEACTIVATE) IsPeeking = false;
        base.WndProc(ref m);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!_dialogOpen && !IsPeeking) Hide();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
        {
            _hiddenAt = Environment.TickCount64;
            IsPeeking = false;
            CancelDrag();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode != Keys.Escape) return;
        if (_draggedTile is not null) CancelDrag();
        else Hide();
    }

    // Alt+F4 should hide the pop-up, not destroy it.
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _addMenu.Dispose();
            _settingsMenu.Dispose();
            _tileMenu.Dispose();
            _toolTip.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => ButtonColor;
        public override Color MenuBorder => ButtonHover;
        public override Color MenuItemBorder => ButtonHover;
        public override Color MenuItemSelected => MenuHover;
    }

    /// <summary>Draws the highlighted menu item itself, so Windows' own colour never shows.</summary>
    private sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new MenuColors()) => RoundedEdges = false;

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return; // the menu's background shows through
            using var brush = new SolidBrush(MenuHover);
            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }

        // The full height of the item, so the text sits in its middle; it stays on the left.
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextRectangle = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
            e.TextFormat = (e.TextFormat & ~(TextFormatFlags.Top | TextFormatFlags.Bottom))
                | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine;
            base.OnRenderItemText(e);
        }
    }

    // Rounded corners on Windows 11; ignored by Windows 10.
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2; // DWMWCP_ROUND
        _ = DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
