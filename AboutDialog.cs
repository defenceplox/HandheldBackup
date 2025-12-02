using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

public class AboutDialog : Form
{
    public AboutDialog()
    {
        Text = "About";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(400, 200);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var asm = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var name = asm.GetName();
        var version = name.Version?.ToString() ?? "Unknown";

        var lblTitle = new Label { Text = name.Name, Font = new Font(FontFamily.GenericSansSerif, 12F, FontStyle.Bold), AutoSize = true, Location = new Point(12, 12) };
        var lblVersion = new Label { Text = $"Version: {version}", AutoSize = true, Location = new Point(12, 44) };
        var lblAuthor = new Label { Text = "Creator: defen", AutoSize = true, Location = new Point(12, 68) };
        var lblInfo = new Label { Text = "GBACartBackup — Backup save files from various handhelds.", AutoSize = true, Location = new Point(12, 96) };

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(ClientSize.Width - 90, ClientSize.Height - 40), Size = new Size(75, 23) };
        ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

        Controls.Add(lblTitle);
        Controls.Add(lblVersion);
        Controls.Add(lblAuthor);
        Controls.Add(lblInfo);
        Controls.Add(ok);

        AcceptButton = ok;
    }
}
