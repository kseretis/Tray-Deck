namespace TrayDeck.Forms;

/// <summary>Asks for the name of a new deck folder.</summary>
internal sealed class FolderNameForm : Form
{
    private readonly TextBox _name;

    public string FolderName => _name.Text.Trim();

    public FolderNameForm()
    {
        Text = "New folder";
        Font = new Font("Segoe UI", 9f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        TopMost = true; // the deck is always on top, and would otherwise cover this window
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        _name = new TextBox { Width = LogicalToDeviceUnits(240), MaxLength = 60, AccessibleName = "Folder name" };
        var ok = new Button { Text = "Create", DialogResult = DialogResult.OK, AutoSize = true, Enabled = false };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        _name.TextChanged += (_, _) => ok.Enabled = FolderName.Length > 0;

        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Anchor = AnchorStyles.Right
        };
        buttons.Controls.AddRange([cancel, ok]);

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(LogicalToDeviceUnits(12))
        };
        layout.Controls.Add(new Label { Text = "Folder name:", AutoSize = true });
        layout.Controls.Add(_name);
        layout.Controls.Add(buttons);
        Controls.Add(layout);

        AcceptButton = ok;
        CancelButton = cancel;
    }
}
