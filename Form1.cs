using System;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;
using System.Collections.Generic;

namespace GBACartBackup
{
    public partial class Form1 : Form
    {
        private BackupManager backupManager;
        private IMediaSource gbaSource;
        private MediaRegistry mediaRegistry;
        private IMediaSource? lastDetectedUnknownSource;
        private string? _lastCartColor;

        // Windows device change messages
        private const int WM_DEVICECHANGE = 0x0219;
        private const int DBT_DEVICEARRIVAL = 0x8000;
        private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;

        public Form1()
        {
            InitializeComponent();

            var settings = SettingsManager.Load();
            var defaultDestination = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "HandheldSaves");
            var destination = string.IsNullOrEmpty(settings.Destination) ? defaultDestination : settings.Destination!;

            backupManager = new BackupManager(destination);
            mediaRegistry = new MediaRegistry();

            // default source
            gbaSource = mediaRegistry.GetDefaultSource() ?? throw new InvalidOperationException("No default media source available.");

            txtDestination.Text = destination;
            RefreshLogView();
            RefreshStatus();

            // Set initial enabled state for backup button
            btnBackupNow.Enabled = gbaSource.GetRootPath() != null;

            // Attempt to load provided logo from application folder/resources, otherwise generate one
            var exeDir = AppDomain.CurrentDomain.BaseDirectory;
            var candidate1 = Path.Combine(exeDir, "gba_logo.png");
            var candidate2 = Path.Combine(exeDir, "Resources", "gba_logo.png");

            try
            {
                if (File.Exists(candidate1))
                {
                    picGBA.Image = Image.FromFile(candidate1);
                }
                else if (File.Exists(candidate2))
                {
                    picGBA.Image = Image.FromFile(candidate2);
                }
                else
                {
                    picGBA.Image = CreateGbaLogo(48, 48);
                }
            }
            catch
            {
                picGBA.Image = CreateGbaLogo(48, 48);
            }

            picGBA.Visible = false;
            UpdateLogoVisibility();

            // wire settings button
            Settings.Click += Settings_Click;
        }

        private void Settings_Click(object? sender, EventArgs e)
        {
            using (var dlg = new SettingsForm())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    MessageBox.Show("Settings saved.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            // Additionally offer per-media assignment dialog
            ShowMediaAssignmentDialog();
        }

        private void ShowMediaAssignmentDialog()
        {
            try
            {
                var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Removable).ToList();
                if (drives.Count == 0)
                {
                    MessageBox.Show("No removable drives detected to assign.", "Assign Media", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var frm = new Form { Text = "Assign Media to System", Width = 480, Height = 200, StartPosition = FormStartPosition.CenterParent })
                {
                    var comboDrive = new ComboBox { Left = 10, Top = 10, Width = 420, DropDownStyle = ComboBoxStyle.DropDownList };
                    foreach (var d in drives) comboDrive.Items.Add(d.RootDirectory.FullName);
                    comboDrive.SelectedIndex = 0;
                    frm.Controls.Add(comboDrive);

                    var comboSystem = new ComboBox { Left = 10, Top = 45, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
                    var systems = new[] { "NintendoDS", "GameBoyAdvance", "GameBoyColor", "GameBoy", "Unknown" };
                    foreach (var s in systems) comboSystem.Items.Add(s);
                    comboSystem.SelectedIndex = 0;
                    frm.Controls.Add(comboSystem);

                    var btnAssign = new Button { Text = "Assign", Left = 320, Top = 45, Width = 110 };
                    btnAssign.Click += (s, e) =>
                    {
                        var root = comboDrive.SelectedItem as string;
                        var system = comboSystem.SelectedItem as string;
                        if (!string.IsNullOrEmpty(root))
                        {
                            if (string.IsNullOrEmpty(system) || system == "Unknown")
                                SettingsManager.SetAssignedSystemForRoot(root, null);
                            else
                                SettingsManager.SetAssignedSystemForRoot(root, system);

                            MessageBox.Show($"Assigned {root} => {system}", "Assigned", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            frm.DialogResult = DialogResult.OK;
                            frm.Close();
                        }
                    };
                    frm.Controls.Add(btnAssign);

                    frm.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Assign Media Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateLogoVisibility()
        {
            var root = gbaSource.GetRootPath();
            picGBA.Visible = root != null;
        }

        private Bitmap CreateGbaLogo(int width, int height)
        {
            // Simple pixel-art style logo (16-bit palette feel) scaled to requested size
            int px = 16;
            var bmp = new Bitmap(px, px);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(45, 145, 255)); // GBA blue-ish background
            }

            // Draw letters 'GBA' in a chunky pixel font
            void Set(int x, int y, Color c) { bmp.SetPixel(x, y, c); }
            Color fg = Color.FromArgb(255, 255, 240);
            Color accent = Color.FromArgb(255, 200, 60);

            // Pattern for G (6x6) at left
            int ox = 1, oy = 4;
            int[,] gPattern = new int[,]
            {
                {1,1,1,1,0,0},
                {1,0,0,0,0,0},
                {1,0,1,1,1,0},
                {1,0,0,0,1,0},
                {1,1,1,1,1,0},
                {0,0,0,0,0,0},
            };
            for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) if (gPattern[y, x] == 1) Set(ox + x, oy + y, fg);

            // B pattern (6x6)
            ox = 8; oy = 4;
            int[,] bPattern = new int[,]
            {
                {1,1,1,0,0,0},
                {1,0,0,1,0,0},
                {1,1,1,0,0,0},
                {1,0,0,1,0,0},
                {1,1,1,0,0,0},
                {0,0,0,0,0,0},
            };
            for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) if (bPattern[y, x] == 1) Set(ox + x, oy + y, fg);

            // Accent pixel
            Set(14, 2, accent);

            // Scale bitmap to requested size
            var outBmp = new Bitmap(width, height);
            using (var g = Graphics.FromImage(outBmp))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(bmp, new Rectangle(0, 0, width, height), new Rectangle(0, 0, px, px), GraphicsUnit.Pixel);
            }

            return outBmp;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_DEVICECHANGE)
            {
                if ((int)m.WParam == DBT_DEVICEARRIVAL)
                {
                    // device arrived
                    _ = OnDeviceChangedAsync(true);
                }
                else if ((int)m.WParam == DBT_DEVICEREMOVECOMPLETE)
                {
                    // device removed
                    _ = OnDeviceChangedAsync(false);
                }
            }

            base.WndProc(ref m);
        }

        private async Task OnDeviceChangedAsync(bool arrived)
        {
            // small delay to allow the OS to initialize the drive
            await Task.Delay(500);

            // marshal back to UI thread
            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(() =>
                {
                    if (arrived)
                    {
                        // When a device arrives, ALWAYS check what it is
                        CheckForMediaAndIdentify();
                    }
                    else
                    {
                        // Device removed - reset detection
                        lastDetectedUnknownSource = null;
                        _lastCartColor = null;
                        RefreshStatus();
                        btnBackupNow.Enabled = false;
                        UpdateLogoVisibility();
                    }
                });
            }
        }

        private void CheckForMediaAndIdentify()
        {
            try
            {
                var drives = DriveInfo.GetDrives()
                    .Where(d => d.IsReady && d.DriveType == DriveType.Removable)
                    .ToList();

                if (drives.Count == 0)
                    return;

                // Check if it's a known GBA cart
                var gbaPath = gbaSource.GetRootPath();
                if (gbaPath != null)
                {
                    // It's a GBA cart, use that
                    lastDetectedUnknownSource = null;
                    RefreshStatus();
                    btnBackupNow.Enabled = true;
                    RefreshLogView();
                    UpdateLogoVisibility();
                    return;
                }

                // Not a GBA cart - find unknown drives and ask user to identify them
                var unknownDrives = new List<DriveInfo>();
                foreach (var drive in drives)
                {
                    var root = drive.RootDirectory.FullName;
                    // Make sure it's not the GBA cart
                    if (gbaPath != null && gbaPath == root)
                        continue;

                    unknownDrives.Add(drive);
                }

                if (unknownDrives.Count > 0)
                {
                    // Show dialog to identify the media
                    using (var dlg = new SystemIdentificationDialog())
                    {
                        // If previously assigned, pre-select the system and skip dialog
                        var assigned = SettingsManager.GetAssignedSystemForRoot(unknownDrives[0].RootDirectory.FullName);
                        if (!string.IsNullOrEmpty(assigned))
                        {
                            lastDetectedUnknownSource = new GenericMediaSource(
                                unknownDrives[0].RootDirectory.FullName,
                                assigned,
                                assigned
                            );

                            _lastCartColor = null;
                            RefreshStatus();
                            btnBackupNow.Enabled = true;
                            RefreshLogView();
                            UpdateLogoVisibility();
                            return;
                        }

                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            // Create GenericMediaSource with system type information
                            lastDetectedUnknownSource = new GenericMediaSource(
                                unknownDrives[0].RootDirectory.FullName,
                                dlg.SelectedSystemType,  // Pass system type
                                dlg.SelectedSystemType   // Use as volume label for display
                            );

                            // Store the color for use in backup
                            _lastCartColor = dlg.CartColor;

                            // Update status with the identified system
                            RefreshStatus();
                            btnBackupNow.Enabled = true;

                            // Store the metadata for later use
                            StoreMediaMetadata(dlg.SelectedSystemType, dlg.CartColor, dlg.CartNickname);

                            // Persist assignment for this media
                            SettingsManager.SetAssignedSystemForRoot(unknownDrives[0].RootDirectory.FullName, dlg.SelectedSystemType);

                            RefreshLogView();
                            UpdateLogoVisibility();
                        }
                        else
                        {
                            // User cancelled - reset state
                            lastDetectedUnknownSource = null;
                            _lastCartColor = null;
                            RefreshStatus();
                            btnBackupNow.Enabled = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error but don't crash
                System.Diagnostics.Debug.WriteLine($"Error checking for media: {ex.Message}");
            }
        }

        private void StoreMediaMetadata(string? systemType, string? color, string? nickname)
        {
            try
            {
                // Store metadata in a JSON file alongside backup logs for future reference
                var metadataPath = Path.Combine(backupManager.GetDestination(), "media_metadata.json");
                var metadata = new Dictionary<string, object>
                {
                    { "system_type", systemType ?? "Unknown" },
                    { "color", color ?? "Unknown" },
                    { "nickname", nickname ?? "" },
                    { "identified_date", DateTime.Now.ToString("o") }
                };

                var json = Newtonsoft.Json.JsonConvert.SerializeObject(metadata, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(metadataPath, json);
            }
            catch { }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void listBackups_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        // Matches the Designer: btnBackupNow.Click += button1_Click;
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                var source = lastDetectedUnknownSource ?? gbaSource;

                // If we have color information, use it as a variant
                string? variant = null;
                if (lastDetectedUnknownSource != null && !string.IsNullOrEmpty(_lastCartColor))
                {
                    variant = _lastCartColor;
                }

                int copied = backupManager.Backup(source, variant);
                RefreshLogView();
                RefreshStatus();
                MessageBox.Show($"Backup complete. {copied} files copied.", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Backup Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCloneCard_Click(object sender, EventArgs e)
        {
            try
            {
                var source = lastDetectedUnknownSource ?? gbaSource;
                var cloneDir = backupManager.CloneCard(source);
                MessageBox.Show($"Clone completed to:\n{cloneDir}", "Clone SD Card",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Clone Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshLogView()
        {
            listBackups.BeginUpdate();
            listBackups.Items.Clear();
            foreach (var kvp in backupManager.Log.LastBackups.OrderBy(k => k.Key))
            {
                var item = new ListViewItem(kvp.Key);
                item.SubItems.Add(kvp.Value.ToString("yyyy-MM-dd HH:mm"));
                listBackups.Items.Add(item);
            }
            listBackups.EndUpdate();
        }

        private void RefreshStatus()
        {
            var source = lastDetectedUnknownSource ?? gbaSource;
            var root = source.GetRootPath();
            var displayName = string.IsNullOrEmpty(source.HumanName) ? source.Name : source.HumanName;
            lblStatus.Text = root != null
                ? $"{displayName} detected at {root}"
                : $"{displayName} not detected";
        }

        private void btnBrowse_Click(object? sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select destination folder for backups";
                dlg.SelectedPath = txtDestination.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtDestination.Text = dlg.SelectedPath;
                    try
                    {
                        backupManager.SetDestination(dlg.SelectedPath);
                        // persist selection
                        var s = SettingsManager.Load();
                        s.Destination = dlg.SelectedPath;
                        SettingsManager.Save(s);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Invalid Destination", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnAbout_Click(object? sender, EventArgs e)
        {
            using (var dlg = new AboutDialog())
            {
                dlg.ShowDialog(this);
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {

        }
    }
}
