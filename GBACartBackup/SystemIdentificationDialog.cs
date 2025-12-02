using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace GBACartBackup
{
    public class SystemIdentificationDialog : Form
    {
        public string? SelectedSystemType { get; private set; }
        public string? CartColor { get; private set; }
        public string? CartNickname { get; private set; }

        private readonly List<string> systemTypes = new()
        {
            "Game Boy Advance",
            "Nintendo DS",
            "Game Boy Color",
            "Game Boy",
            "Other/Unknown"
        };

        private readonly List<string> colorOptions = new()
        {
            "Black",
            "Clear",
            "Clear Blue",
            "Clear Green",
            "Clear Red",
            "Clear Yellow",
            "Clear Purple",
            "Clear Pink",
            "Gold",
            "Indigo",
            "Jungle Green",
            "Milky Blue",
            "Navy",
            "Orange",
            "Pearl Blue",
            "Red",
            "Sakura Pink",
            "Silver",
            "Smoke",
            "Transparent",
            "White",
            "Other"
        };

        public SystemIdentificationDialog()
        {
            SetupControls();
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
        }

        private void SetupControls()
        {
            this.Text = "Identify Game Cartridge";
            this.Width = 400;
            this.Height = 320;
            this.Padding = new Padding(10);

            // Title label
            var lblTitle = new Label
            {
                Text = "A new cartridge has been detected. Please identify it:",
                AutoSize = false,
                Width = 360,
                Height = 40,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.TopLeft
            };
            this.Controls.Add(lblTitle);

            // System Type label and combo
            var lblSystem = new Label
            {
                Text = "System Type:",
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(0, 10, 0, 5)
            };
            this.Controls.Add(lblSystem);

            var cmbSystem = new ComboBox
            {
                Dock = DockStyle.Top,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Name = "cmbSystem"
            };
            foreach (var system in systemTypes)
            {
                cmbSystem.Items.Add(system);
            }
            cmbSystem.SelectedIndex = 0;
            this.Controls.Add(cmbSystem);

            // Color label and combo
            var lblColor = new Label
            {
                Text = "Cartridge Color:",
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(0, 10, 0, 5)
            };
            this.Controls.Add(lblColor);

            var cmbColor = new ComboBox
            {
                Dock = DockStyle.Top,
                Height = 30,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Name = "cmbColor"
            };
            foreach (var color in colorOptions)
            {
                cmbColor.Items.Add(color);
            }
            cmbColor.SelectedIndex = 0;
            this.Controls.Add(cmbColor);

            // Nickname label and textbox
            var lblNickname = new Label
            {
                Text = "Nickname (optional):",
                AutoSize = true,
                Dock = DockStyle.Top,
                Padding = new Padding(0, 10, 0, 5)
            };
            this.Controls.Add(lblNickname);

            var txtNickname = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 30,
                Name = "txtNickname"
            };
            this.Controls.Add(txtNickname);

            // Buttons panel
            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(10)
            };

            var btnCancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Width = 80,
                Height = 30
            };
            btnCancel.Click += (s, e) =>
            {
                SelectedSystemType = null;
                CartColor = null;
                CartNickname = null;
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            btnPanel.Controls.Add(btnCancel);

            var btnOK = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Width = 80,
                Height = 30
            };
            btnOK.Click += (s, e) =>
            {
                SelectedSystemType = cmbSystem.SelectedItem?.ToString();
                CartColor = cmbColor.SelectedItem?.ToString();
                CartNickname = string.IsNullOrWhiteSpace(txtNickname.Text) ? null : txtNickname.Text.Trim();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            btnPanel.Controls.Add(btnOK);

            this.Controls.Add(btnPanel);
        }
    }
}
