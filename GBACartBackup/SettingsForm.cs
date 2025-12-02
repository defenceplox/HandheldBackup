using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;

namespace GBACartBackup
{
    public class SettingsForm : Form
    {
        private readonly Dictionary<string, TextBox> textBoxes = new();

        public SettingsForm(BackupManager? manager, Action? rescanAction = null)
        {
            Text = "Settings";
            Width = 760;
            Height = 540;
            StartPosition = FormStartPosition.CenterParent;

            var tabs = new TabControl { Dock = DockStyle.Fill };            
            Controls.Add(tabs);

            // ---- General tab ----
            var tabGeneral = new TabPage("General");
            tabs.TabPages.Add(tabGeneral);

            var lblAuto = new Label { Text = "Auto-assignment", Left = 10, Top = 10, AutoSize = true };
            tabGeneral.Controls.Add(lblAuto);

            var chkAutoVolume = new CheckBox { Text = "Auto-assign by volume label", Left = 10, Top = 36, Width = 300 };
            chkAutoVolume.Checked = SettingsManager.GetAutoAssignByVolumeLabel();
            tabGeneral.Controls.Add(chkAutoVolume);

            var chkAutoMarker = new CheckBox { Text = "Auto-assign by marker files", Left = 10, Top = 64, Width = 300 };
            chkAutoMarker.Checked = SettingsManager.GetAutoAssignByMarkers();
            tabGeneral.Controls.Add(chkAutoMarker);

            var btnOpenBackups = new Button { Text = "Open Backups Folder", Left = 10, Top = 100, Width = 160 };
            btnOpenBackups.Click += (s, e) =>
            {
                try
                {
                    if (manager != null)
                    {
                        var path = manager.GetDestination();
                        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                    }
                }
                catch { }
            };
            tabGeneral.Controls.Add(btnOpenBackups);

            var btnRescan = new Button { Text = "Rescan Now", Left = 180, Top = 100, Width = 120 };
            btnRescan.Click += (s, e) => { try { rescanAction?.Invoke(); } catch { } };
            tabGeneral.Controls.Add(btnRescan);

            // Default save paths area
            var grpPaths = new GroupBox { Text = "Default save paths (relative to media root)", Left = 10, Top = 140, Width = 710, Height = 260 };            
            tabGeneral.Controls.Add(grpPaths);

            var systems = new[] { "NintendoDS", "GameBoyAdvance", "GameBoyColor", "GameBoy" };
            int y = 20;
            foreach (var sys in systems)
            {
                var lbl = new Label { Text = sys + ":", Left = 10, Top = y + 6, AutoSize = true };
                grpPaths.Controls.Add(lbl);

                var txt = new TextBox { Left = 120, Top = y, Width = 460 };
                txt.Text = SettingsManager.GetDefaultSavePathFor(sys);
                grpPaths.Controls.Add(txt);
                textBoxes[sys] = txt;

                var btnBrowse = new Button { Text = "Browse...", Left = 590, Top = y - 2, Width = 100 };
                btnBrowse.Click += (s, e) =>
                {
                    using (var dlg = new FolderBrowserDialog())
                    {
                        dlg.Description = "Select folder relative to the media root (select a folder on a sample mounted drive to capture path).";
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            var path = dlg.SelectedPath;
                            try
                            {
                                var root = Path.GetPathRoot(path);
                                if (!string.IsNullOrEmpty(root) && path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                                {
                                    var rel = path.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                                    txt.Text = rel.Replace(Path.DirectorySeparatorChar, Path.DirectorySeparatorChar);
                                }
                                else
                                {
                                    txt.Text = path;
                                }
                            }
                            catch { txt.Text = path; }
                        }
                    }
                };
                grpPaths.Controls.Add(btnBrowse);

                y += 40;
            }

            // ---- Assignments tab ----
            var tabAssign = new TabPage("Assignments");
            tabs.TabPages.Add(tabAssign);

            var assignList = new ListView { Left = 10, Top = 10, Width = 620, Height = 300, View = View.Details, FullRowSelect = true };
            assignList.Columns.Add("Media Root", 320);
            assignList.Columns.Add("Assigned System", 280);
            tabAssign.Controls.Add(assignList);

            var btnRemoveAssign = new Button { Text = "Remove", Left = 640, Top = 10, Width = 90 };
            btnRemoveAssign.Click += (s, e) =>
            {
                if (assignList.SelectedItems.Count > 0)
                {
                    var root = assignList.SelectedItems[0].Text;
                    SettingsManager.SetAssignedSystemForRoot(root, null);
                    assignList.Items.Remove(assignList.SelectedItems[0]);
                }
            };
            tabAssign.Controls.Add(btnRemoveAssign);

            // Add assignment controls
            var comboDrive = new ComboBox { Left = 10, Top = 320, Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
            try
            {
                foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Removable))
                    comboDrive.Items.Add(d.RootDirectory.FullName);
                if (comboDrive.Items.Count > 0) comboDrive.SelectedIndex = 0;
            }
            catch { }
            tabAssign.Controls.Add(comboDrive);

            var comboSystem = new ComboBox { Left = 340, Top = 320, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            var systemsList = new[] { "NintendoDS", "GameBoyAdvance", "GameBoyColor", "GameBoy", "Unknown" };
            foreach (var s in systemsList) comboSystem.Items.Add(s);
            comboSystem.SelectedIndex = 0;
            tabAssign.Controls.Add(comboSystem);

            var btnAddAssign = new Button { Text = "Add Assignment", Left = 560, Top = 320, Width = 120 };
            btnAddAssign.Click += (s, e) =>
            {
                var root = comboDrive.SelectedItem as string;
                var sys = comboSystem.SelectedItem as string;
                if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(sys))
                {
                    MessageBox.Show("Select a drive and a system to assign.", "Invalid", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                SettingsManager.SetAssignedSystemForRoot(root!, sys == "Unknown" ? null : sys);
                var existing = assignList.Items.Cast<ListViewItem>().FirstOrDefault(i => string.Equals(i.Text, root, StringComparison.OrdinalIgnoreCase));
                if (existing != null) existing.SubItems[1].Text = sys!; else assignList.Items.Add(new ListViewItem(new[] { root!, sys! }));
            };
            tabAssign.Controls.Add(btnAddAssign);

            // populate assignments
            try
            {
                var assigns = SettingsManager.Load().MediaAssignments ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kvp in assigns)
                    assignList.Items.Add(new ListViewItem(new[] { kvp.Key, kvp.Value }));
            }
            catch { }

            // ---- Rules tab ----
            var tabRules = new TabPage("Rules");
            tabs.TabPages.Add(tabRules);

            var lblMarkers = new Label { Text = "Marker rules (filename => system):", Left = 10, Top = 10, AutoSize = true };
            tabRules.Controls.Add(lblMarkers);

            var markerList = new ListView { Left = 10, Top = 34, Width = 620, Height = 160, View = View.Details, FullRowSelect = true };
            markerList.Columns.Add("Marker File", 320);
            markerList.Columns.Add("System", 300);
            tabRules.Controls.Add(markerList);

            var btnAddMarker = new Button { Text = "Add", Left = 640, Top = 34, Width = 80 };
            btnAddMarker.Click += (s, e) =>
            {
                using (var dlg = new AddRuleDialog("Add Marker Rule", "Marker filename (e.g. TTMENU.DAT)", "System key (e.g. NintendoDS)"))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        if (string.IsNullOrWhiteSpace(dlg.ValueA) || string.IsNullOrWhiteSpace(dlg.ValueB)) MessageBox.Show("Marker and system cannot be empty.");
                        else if (markerList.Items.Cast<ListViewItem>().Any(i => string.Equals(i.SubItems[0].Text, dlg.ValueA, StringComparison.OrdinalIgnoreCase))) MessageBox.Show("Marker already exists.");
                        else markerList.Items.Add(new ListViewItem(new[] { dlg.ValueA, dlg.ValueB }));
                    }
                }
            };
            tabRules.Controls.Add(btnAddMarker);

            var btnRemoveMarker = new Button { Text = "Remove", Left = 640, Top = 74, Width = 80 };
            btnRemoveMarker.Click += (s, e) => { if (markerList.SelectedItems.Count > 0) markerList.Items.Remove(markerList.SelectedItems[0]); };
            tabRules.Controls.Add(btnRemoveMarker);

            var lblVolumes = new Label { Text = "Volume label rules (substring => system):", Left = 10, Top = 210, AutoSize = true };
            tabRules.Controls.Add(lblVolumes);

            var volList = new ListView { Left = 10, Top = 236, Width = 620, Height = 160, View = View.Details, FullRowSelect = true };
            volList.Columns.Add("Label Substring", 320);
            volList.Columns.Add("System", 300);
            tabRules.Controls.Add(volList);

            var btnAddVol = new Button { Text = "Add", Left = 640, Top = 236, Width = 80 };
            btnAddVol.Click += (s, e) =>
            {
                using (var dlg = new AddRuleDialog("Add Volume Label Rule", "Label substring (e.g. NDS)", "System key (e.g. NintendoDS)"))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        if (string.IsNullOrWhiteSpace(dlg.ValueA) || string.IsNullOrWhiteSpace(dlg.ValueB)) MessageBox.Show("Label and system cannot be empty.");
                        else if (volList.Items.Cast<ListViewItem>().Any(i => string.Equals(i.SubItems[0].Text, dlg.ValueA, StringComparison.OrdinalIgnoreCase))) MessageBox.Show("Label rule already exists.");
                        else volList.Items.Add(new ListViewItem(new[] { dlg.ValueA, dlg.ValueB }));
                    }
                }
            };
            tabRules.Controls.Add(btnAddVol);

            var btnRemoveVol = new Button { Text = "Remove", Left = 640, Top = 276, Width = 80 };
            btnRemoveVol.Click += (s, e) => { if (volList.SelectedItems.Count > 0) volList.Items.Remove(volList.SelectedItems[0]); };
            tabRules.Controls.Add(btnRemoveVol);

            // populate rules
            try
            {
                var markers = SettingsManager.GetMarkerRules();
                foreach (var kvp in markers) markerList.Items.Add(new ListViewItem(new[] { kvp.Key, kvp.Value }));

                var vols = SettingsManager.GetVolumeLabelRules();
                foreach (var kvp in vols) volList.Items.Add(new ListViewItem(new[] { kvp.Key, kvp.Value }));
            }
            catch { }

            // ---- Backups tab ----
            var tabBackups = new TabPage("Backups");
            tabs.TabPages.Add(tabBackups);

            var backedList = new ListView { Left = 10, Top = 10, Width = 720, Height = 420, View = View.Details, FullRowSelect = true };
            backedList.Columns.Add("System", 360);
            backedList.Columns.Add("Last Backup", 340);
            tabBackups.Controls.Add(backedList);

            if (manager != null)
            {
                try
                {
                    var dest = manager.GetDestination();
                    var root = Path.Combine(dest, "handheldsaves");
                    if (Directory.Exists(root))
                    {
                        var dirs = Directory.GetDirectories(root);
                        foreach (var dir in dirs)
                        {
                            var systemName = Path.GetFileName(dir);
                            DateTime last = DateTime.MinValue;
                            try
                            {
                                var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
                                if (files.Length > 0) last = files.Select(f => File.GetLastWriteTime(f)).Max(); else last = Directory.GetLastWriteTime(dir);
                            }
                            catch { last = Directory.GetLastWriteTime(dir); }

                            var lvi = new ListViewItem(systemName);
                            lvi.SubItems.Add(last == DateTime.MinValue ? "-" : last.ToString("yyyy-MM-dd HH:mm"));
                            backedList.Items.Add(lvi);
                        }
                    }
                }
                catch { }
            }

            // Save / Cancel buttons at bottom-right
            var btnSave = new Button { Text = "Save", Width = 100, Left = ClientSize.Width - 220, Top = ClientSize.Height - 50, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnSave.Click += (s, e) =>
            {
                // Validate marker rules and volume rules
                var markerKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (ListViewItem it in markerList.Items)
                {
                    var key = it.SubItems[0].Text.Trim();
                    if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(it.SubItems[1].Text.Trim())) { MessageBox.Show("Marker rules must have both filename and system."); return; }
                    if (!markerKeys.Add(key)) { MessageBox.Show($"Duplicate marker: {key}"); return; }
                }
                var volKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (ListViewItem it in volList.Items)
                {
                    var key = it.SubItems[0].Text.Trim();
                    if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(it.SubItems[1].Text.Trim())) { MessageBox.Show("Volume label rules must have both label and system."); return; }
                    if (!volKeys.Add(key)) { MessageBox.Show($"Duplicate volume label rule: {key}"); return; }
                }

                // save auto-assign toggles
                SettingsManager.SetAutoAssignByVolumeLabel(chkAutoVolume.Checked);
                SettingsManager.SetAutoAssignByMarkers(chkAutoMarker.Checked);

                // save marker rules
                var markerRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (ListViewItem it in markerList.Items) markerRules[it.SubItems[0].Text] = it.SubItems[1].Text;
                SettingsManager.SetMarkerRules(markerRules);

                // save volume rules
                var volRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (ListViewItem it in volList.Items) volRules[it.SubItems[0].Text] = it.SubItems[1].Text;
                SettingsManager.SetVolumeLabelRules(volRules);

                // save default paths
                foreach (var kvp in textBoxes) SettingsManager.SetDefaultSavePathFor(kvp.Key, kvp.Value.Text ?? string.Empty);

                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnSave);

            var btnCancel = new Button { Text = "Cancel", Width = 100, Left = ClientSize.Width - 110, Top = ClientSize.Height - 50, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            // Adjust layout of buttons after control creation
            this.Load += (s, e) =>
            {
                btnSave.Left = ClientSize.Width - 220;
                btnSave.Top = ClientSize.Height - 50;
                btnCancel.Left = ClientSize.Width - 110;
                btnCancel.Top = ClientSize.Height - 50;
            };
        }
    }

    // Small helper dialog to add simple key/value rules
    public class AddRuleDialog : Form
    {
        public string ValueA { get; private set; } = string.Empty;
        public string ValueB { get; private set; } = string.Empty;

        public AddRuleDialog(string title, string promptA, string promptB)
        {
            Text = title;
            Width = 420;
            Height = 180;
            StartPosition = FormStartPosition.CenterParent;

            var lblA = new Label { Text = promptA, Left = 10, Top = 10, Width = 380 };
            var txtA = new TextBox { Left = 10, Top = 32, Width = 380 };
            var lblB = new Label { Text = promptB, Left = 10, Top = 60, Width = 380 };
            var txtB = new TextBox { Left = 10, Top = 82, Width = 380 };

            var btnOk = new Button { Text = "OK", Left = 220, Top = 112, Width = 80 };
            btnOk.Click += (s, e) => { ValueA = txtA.Text ?? string.Empty; ValueB = txtB.Text ?? string.Empty; DialogResult = DialogResult.OK; Close(); };

            var btnCancel = new Button { Text = "Cancel", Left = 310, Top = 112, Width = 80 };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { lblA, txtA, lblB, txtB, btnOk, btnCancel });
        }
    }
}
