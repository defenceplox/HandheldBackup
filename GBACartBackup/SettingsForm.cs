using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GBACartBackup
{
    public class SettingsForm : Form
    {
        private readonly Dictionary<string, TextBox> textBoxes = new();

        public SettingsForm()
        {
            this.Text = "Settings";
            this.Width = 500;
            this.Height = 300;
            this.StartPosition = FormStartPosition.CenterParent;

            var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(10) };
            this.Controls.Add(panel);

            var systems = new[] { "NintendoDS", "GameBoyAdvance", "GameBoyColor", "GameBoy" };

            int y = 0;
            foreach (var sys in systems)
            {
                var lbl = new Label { Text = sys + " default save path (relative to media root):", AutoSize = true, Left = 10, Top = y + 6 };
                panel.Controls.Add(lbl);

                var txt = new TextBox { Left = 10, Top = y + 28, Width = 420 };                
                txt.Text = SettingsManager.GetDefaultSavePathFor(sys);
                panel.Controls.Add(txt);
                textBoxes[sys] = txt;

                var btnBrowse = new Button { Text = "Browse...", Left = 440, Top = y + 26, Width = 60 };
                btnBrowse.Click += (s, e) =>
                {
                    using (var dlg = new FolderBrowserDialog())
                    {
                        dlg.Description = "Select folder relative to the media root (select a folder on a sample mounted drive to capture path).";
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            // store the selected absolute path; convert to relative by trimming drive root if possible
                            var path = dlg.SelectedPath;
                            // simple heuristic: if path contains a drive root like C:\, take the subpath after the drive root
                            try
                            {
                                var root = System.IO.Path.GetPathRoot(path);
                                if (!string.IsNullOrEmpty(root) && path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                                {
                                    var rel = path.Substring(root.Length).TrimStart(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
                                    textBoxes[sys].Text = rel.Replace(System.IO.Path.DirectorySeparatorChar, '\\');
                                }
                                else
                                {
                                    textBoxes[sys].Text = path;
                                }
                            }
                            catch { textBoxes[sys].Text = path; }
                        }
                    }
                };
                panel.Controls.Add(btnBrowse);

                y += 70;
            }

            var btnSave = new Button { Text = "Save", Left = 320, Width = 80, Top = y + 10 };            
            btnSave.Click += (s, e) =>
            {
                foreach (var kvp in textBoxes)
                {
                    SettingsManager.SetDefaultSavePathFor(kvp.Key, kvp.Value.Text ?? string.Empty);
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            var btnCancel = new Button { Text = "Cancel", Left = 410, Width = 80, Top = y + 10 };
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            panel.Controls.Add(btnSave);
            panel.Controls.Add(btnCancel);
        }
    }
}
